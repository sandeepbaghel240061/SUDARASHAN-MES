using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace MES.IntegrationTests;

/// <summary>
/// System validation checks (Phase 11). They protect properties that must hold for the whole API, not one module:
/// every endpoint is protected, the documented contract is served, and the API holds up under simultaneous use.
/// The protocol that a validation team runs by hand is in documentation/Validation.
/// </summary>
[Collection(nameof(ApiCollection))]
public class ValidationTests(MesApiFactory factory)
{
    /// <summary>The only API routes that may be called without a user token, and why.</summary>
    private static readonly string[] AnonymousRoutePrefixes =
    [
        "/api/v1/auth/login",      // signing in needs no token
        "/api/v1/auth/refresh",    // the refresh token is the credential
        "/api/v1/edge/",           // edge gateways authenticate with their gateway key
    ];

    [Fact]
    public void Every_api_route_requires_authorization_except_the_documented_anonymous_ones()
    {
        var endpointDataSource = factory.Services.GetRequiredService<EndpointDataSource>();
        var apiRoutes = endpointDataSource.Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText?.StartsWith("/api/", StringComparison.OrdinalIgnoreCase) == true)
            .ToList();
        apiRoutes.Count.ShouldBeGreaterThan(100, "the API route table looks empty");

        var unprotectedRoutes = new List<string>();
        foreach (var route in apiRoutes)
        {
            var routeText = route.RoutePattern.RawText!;
            var isAllowedToBeAnonymous = AnonymousRoutePrefixes.Any(
                prefix => routeText.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            if (isAllowedToBeAnonymous)
            {
                continue;
            }

            var requiresAuthorization = route.Metadata.GetMetadata<IAuthorizeData>() is not null;
            var allowsAnonymous = route.Metadata.GetMetadata<IAllowAnonymous>() is not null;
            if (!requiresAuthorization || allowsAnonymous)
            {
                unprotectedRoutes.Add(routeText);
            }
        }

        unprotectedRoutes.ShouldBeEmpty("these API routes can be called without signing in");
    }

    [Fact]
    public async Task Anonymous_calls_to_protected_areas_are_refused_with_401()
    {
        var anonymous = factory.CreateClient();
        string[] protectedUrls =
        [
            "/api/v1/users",
            "/api/v1/machines/gateways",
            "/api/v1/reporting/datasets",
            "/api/v1/analytics/metrics",
            "/api/v1/organization/tree"
        ];

        foreach (var url in protectedUrls)
        {
            (await anonymous.GetAsync(url)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized, url);
        }
    }

    [Fact]
    public async Task The_api_contract_is_published_and_lists_the_modules()
    {
        var response = await factory.CreateClient().GetAsync("/openapi/v1.json");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var contract = await response.Content.ReadAsStringAsync();
        contract.ShouldContain("/api/v1/auth/login");
        contract.ShouldContain("/api/v1/reporting/run");
        contract.ShouldContain("/api/v1/machines/gateways");
    }

    [Fact]
    public async Task One_account_can_sign_in_many_times_at_the_same_moment()
    {
        // Regression found by the performance tests: parallel sign-ins of one account used to fail with
        // 409 Conflict because each one rewrote the whole user row.
        var simultaneousSignIns = Enumerable.Range(0, 12)
            .Select(_ => factory.GetTokenAsync("admin", MesApiFactory.AdminPassword));

        var tokens = await Task.WhenAll(simultaneousSignIns);

        tokens.Distinct().Count().ShouldBe(12);
    }

    [Fact]
    public async Task A_report_request_may_leave_out_the_optional_lists()
    {
        var admin = await factory.LoginAsync();

        // Regression found by the performance tests: omitting "columns" and "filters" returned 500.
        var response = await admin.PostJsonAsync(
            "/api/v1/reporting/run",
            new { datasetKey = "production-orders", maximumRows = 10 });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.JsonAsync()).GetProperty("columns").GetArrayLength().ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task Health_endpoint_reports_the_database()
    {
        var response = await factory.CreateClient().GetAsync("/health");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).ShouldBe("Healthy");
    }
}
