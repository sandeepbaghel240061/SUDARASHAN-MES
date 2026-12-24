using System.Net;
using System.Text;
using MES.Deployment;
using MES.Domain.Deployment;
using MES.GlobalProcessManager.Services;
using MES.Shared.Paging;
using Microsoft.Extensions.DependencyInjection;

namespace MES.UnitTests.GlobalProcessManager;

/// <summary>The separate Global Process Manager application answers the deployment services with calls to the MES API.</summary>
public class HttpDeploymentServicesTests
{
    private sealed class RecordingHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<(HttpMethod Method, string PathAndQuery, string Body)> Calls { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            Calls.Add((request.Method, request.RequestUri!.PathAndQuery, body));
            return respond(request);
        }
    }

    private static HttpResponseMessage Json(string text, HttpStatusCode statusCode = HttpStatusCode.OK)
        => new(statusCode) { Content = new StringContent(text, Encoding.UTF8, "application/json") };

    /// <summary>A signed-in client whose HTTP calls go to <paramref name="handler"/>.</summary>
    private static GpmApiClient SignedInClient(RecordingHandler handler)
    {
        var services = new ServiceCollection();
        services.AddHttpClient(GpmApiClient.HttpClientName, httpClient => httpClient.BaseAddress = new Uri("http://api.test/"))
            .ConfigurePrimaryHttpMessageHandler(() => handler);
        var factory = services.BuildServiceProvider().GetRequiredService<IHttpClientFactory>();
        var session = new GpmSession(browserStorage: null!);
        // Tokens are normally kept in the browser; this test only needs them in memory.
        typeof(GpmSession).GetProperty(nameof(GpmSession.AccessToken))!.SetValue(session, "test-token");
        return new GpmApiClient(factory, session);
    }

    [Fact]
    public async Task Listing_packages_sends_the_filter_and_paging_as_query_text_and_the_token_as_bearer()
    {
        string? authorization = null;
        var handler = new RecordingHandler(request =>
        {
            authorization = request.Headers.Authorization?.ToString();
            return Json("""{"items":[],"totalCount":0,"page":1,"pageSize":100}""");
        });
        var service = new HttpDeploymentPackageService(SignedInClient(handler));

        var result = await service.ListAsync(new PackageFilter("DEMO", PackageOrigin.Generated), new PageRequest(1, 100, "gear"));

        result.TotalCount.ShouldBe(0);
        authorization.ShouldBe("Bearer test-token");
        var call = handler.Calls.Single();
        call.Method.ShouldBe(HttpMethod.Get);
        call.PathAndQuery.ShouldStartWith("/api/v1/deployment/packages?");
        call.PathAndQuery.ShouldContain("projectCode=DEMO");
        call.PathAndQuery.ShouldContain("origin=Generated");
        call.PathAndQuery.ShouldContain("search=gear");
    }

    [Fact]
    public async Task Switching_an_environment_off_posts_to_the_active_endpoint()
    {
        var environmentId = Guid.NewGuid();
        var handler = new RecordingHandler(_ => Json(
            $$"""{"id":"{{environmentId}}","code":"PLANT-B","name":"Plant B","kind":"Production","isLocal":false,"isPrimary":false,"requiresApproval":true,"isActive":false}"""));
        var service = new HttpDeploymentEnvironmentService(SignedInClient(handler));

        var environment = await service.SetActiveAsync(environmentId, isActive: false);

        environment.IsActive.ShouldBeFalse();
        var call = handler.Calls.Single();
        call.PathAndQuery.ShouldBe($"/api/v1/deployment/environments/{environmentId}/active");
        call.Body.ShouldContain("\"active\":false");
    }

    [Fact]
    public async Task A_refusal_from_the_api_becomes_a_message_for_the_user()
    {
        var handler = new RecordingHandler(_ => Json("""{"title":"Conflict","detail":"An environment with code PLANT-B already exists."}""", HttpStatusCode.Conflict));
        var service = new HttpDeploymentEnvironmentService(SignedInClient(handler));

        var failure = await Should.ThrowAsync<MesApiException>(
            () => service.CreateAsync(new EnvironmentRequest("PLANT-B", "Plant B", EnvironmentKind.Production, null, null, null, null, false, false)));

        failure.Message.ShouldBe("An environment with code PLANT-B already exists.");
        failure.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Checking_one_service_now_posts_its_id_and_registering_posts_the_request()
    {
        var serviceId = Guid.NewGuid();
        var handler = new RecordingHandler(_ => Json("[]"));
        var hub = new HttpDeploymentServiceHub(SignedInClient(handler));

        await hub.CheckNowAsync(serviceId);
        await hub.CheckNowAsync(null);

        handler.Calls[0].PathAndQuery.ShouldBe($"/api/v1/deployment/services/check?id={serviceId}");
        handler.Calls[1].PathAndQuery.ShouldBe("/api/v1/deployment/services/check");
    }

    [Fact]
    public async Task Pushing_a_package_posts_to_the_push_endpoint()
    {
        var packageId = Guid.NewGuid();
        var handler = new RecordingHandler(_ => Json($$"""{"packageId":"{{packageId}}","projectCode":"P","buildNumber":1,"results":[{"serviceCode":"A","outcome":"Sent","message":"ok"}]}"""));
        var hub = new HttpDeploymentServiceHub(SignedInClient(handler));

        var result = await hub.PushPackageAsync(new PushRequest(packageId, true, null));

        result.Results.Single().Outcome.ShouldBe("Sent");
        handler.Calls.Single().PathAndQuery.ShouldBe("/api/v1/deployment/services/push");
        handler.Calls.Single().Body.ShouldContain("\"deployAfterSend\":true");
    }
}
