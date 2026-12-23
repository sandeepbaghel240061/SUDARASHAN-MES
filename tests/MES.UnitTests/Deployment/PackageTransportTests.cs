using System.Net;
using System.Text;
using MES.Deployment;
using MES.Domain.Deployment;
using Microsoft.Extensions.Options;

namespace MES.UnitTests.Deployment;

public class PackageTransportTests
{
    private sealed class FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<(HttpRequestMessage Request, string Body)> Calls { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            Calls.Add((request, body));
            return respond(request);
        }
    }

    private sealed class FakeFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private static DeploymentEnvironment Target(string? secretName = "berlin-token")
    {
        return new DeploymentEnvironment("BERLIN", "Berlin", EnvironmentKind.Production, null, null, "https://mes-berlin.example.test/", secretName, false, false, false);
    }

    private static HttpPackageTransport Transport(FakeHandler handler, string? secretValue = "secret-123")
    {
        var settings = new DeploymentSettings();
        if (secretValue is not null)
        {
            settings.Secrets["berlin-token"] = secretValue;
        }
        return new HttpPackageTransport(new FakeFactory(handler), Options.Create(settings));
    }

    private static HttpResponseMessage Json(HttpStatusCode status, string json)
    {
        return new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
    }

    [Fact]
    public async Task A_package_is_posted_with_the_secret_as_bearer_token_and_the_remote_id_is_returned()
    {
        var remoteId = Guid.NewGuid();
        var handler = new FakeHandler(_ => Json(HttpStatusCode.Created, $"{{\"id\":\"{remoteId}\"}}"));

        var result = await Transport(handler).SendPackageAsync(Target(), new PackageFile("{}", "abc"), CancellationToken.None);

        result.ShouldBe(remoteId);
        var call = handler.Calls.Single();
        call.Request.RequestUri!.ToString().ShouldBe("https://mes-berlin.example.test/api/v1/deployment/packages/receive");
        call.Request.Headers.Authorization!.Scheme.ShouldBe("Bearer");
        call.Request.Headers.Authorization.Parameter.ShouldBe("secret-123");
        call.Body.ShouldContain("\"checksum\":\"abc\"");
    }

    [Fact]
    public async Task A_refusal_by_the_other_system_is_reported_with_its_answer()
    {
        var handler = new FakeHandler(_ => Json(HttpStatusCode.Forbidden, "{\"title\":\"Forbidden\"}"));

        var exception = await Should.ThrowAsync<DeploymentTransportException>(
            () => Transport(handler).SendPackageAsync(Target(), new PackageFile("{}", "abc"), CancellationToken.None));

        exception.Message.ShouldContain("403");
        exception.Message.ShouldContain("Forbidden");
    }

    [Fact]
    public async Task A_missing_secret_is_reported_without_calling_the_other_system()
    {
        var handler = new FakeHandler(_ => Json(HttpStatusCode.OK, "{}"));

        var exception = await Should.ThrowAsync<DeploymentTransportException>(
            () => Transport(handler, secretValue: null).SendPackageAsync(Target(), new PackageFile("{}", "abc"), CancellationToken.None));

        exception.Message.ShouldContain("berlin-token");
        handler.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task An_unreachable_system_is_reported_as_a_transport_problem()
    {
        var handler = new FakeHandler(_ => throw new HttpRequestException("no route"));

        var exception = await Should.ThrowAsync<DeploymentTransportException>(
            () => Transport(handler).NotifyPrimaryAsync(Target(), new DeploymentNotificationRequest("MAIN", "LINE-3", 1, DateTimeOffset.UtcNow, "engineer"), CancellationToken.None));

        exception.Message.ShouldContain("could not be reached");
    }

    [Fact]
    public async Task Deploying_on_the_remote_side_uses_the_alias_for_its_own_environment()
    {
        var handler = new FakeHandler(_ => Json(HttpStatusCode.OK, "{}"));
        var options = new DeploymentOptions(true, false, false, false, true, "from head office");

        await Transport(handler).DeployOnRemoteAsync(Target(), Guid.NewGuid(), options, CancellationToken.None);

        var call = handler.Calls.Single();
        call.Request.RequestUri!.AbsolutePath.ShouldBe("/api/v1/deployment/actions/deploy");
        call.Body.ShouldContain("\"environmentCode\":\"LOCAL\"");
        call.Body.ShouldContain("\"withDependencies\":true");
    }
}
