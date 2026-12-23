using System.Net;
using System.Text;
using MES.Analytics;
using MES.Application.Abstractions;
using Microsoft.Extensions.Options;

namespace MES.UnitTests.Analytics;

public class PythonServiceClientTests
{
    private sealed class FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];
        public List<string> Bodies { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            Bodies.Add(request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken));
            return respond(request);
        }
    }

    private static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK)
    {
        return new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
    }

    private static PythonServiceClient Client(FakeHandler handler, bool enabled = true, string? baseUrl = "http://analytics:5200", string? key = "k")
    {
        var options = Options.Create(new AnalyticsOptions
        {
            PythonService = new PythonServiceOptions { Enabled = enabled, BaseUrl = baseUrl, ApiKey = key },
        });
        return new PythonServiceClient(new HttpClient(handler), options);
    }

    [Fact]
    public async Task A_forecast_sends_the_key_and_reads_the_answer()
    {
        var handler = new FakeHandler(_ => Json("{\"forecast\":[1.5,2.5],\"lower\":[1,2],\"upper\":[2,3],\"method\":\"holt-linear\"}"));
        var result = await Client(handler).ForecastAsync([1, 2, 3, 4], 2, 7);
        result.Forecast.ShouldBe([1.5, 2.5]);
        result.Method.ShouldBe("holt-linear");
        handler.Requests[0].RequestUri!.ToString().ShouldBe("http://analytics:5200/v1/forecast");
        handler.Requests[0].Headers.GetValues("X-Api-Key").ShouldBe(["k"]);
        handler.Bodies[0].ShouldContain("\"horizon\":2");
        handler.Bodies[0].ShouldContain("\"seasonLength\":7");
    }

    [Fact]
    public async Task Anomalies_are_read_from_the_answer()
    {
        var handler = new FakeHandler(_ => Json("{\"indexes\":[3],\"scores\":[0,0,0,9.1],\"threshold\":3.5,\"method\":\"modified-z-score\"}"));
        var result = await Client(handler).DetectAnomaliesAsync([1, 1, 1, 50], 3.5);
        result.AnomalyIndexes.ShouldBe([3]);
        result.Scores[3].ShouldBe(9.1);
    }

    [Fact]
    public async Task An_error_answer_becomes_a_python_service_exception()
    {
        var handler = new FakeHandler(_ => Json("{\"error\":\"bad\"}", HttpStatusCode.BadRequest));
        var exception = await Should.ThrowAsync<PythonServiceException>(() => Client(handler).ForecastAsync([1, 2, 3], 2, 0));
        exception.Message.ShouldContain("400");
    }

    [Fact]
    public async Task A_client_that_is_not_configured_refuses_and_reports_it()
    {
        var disabled = Client(new FakeHandler(_ => Json("{}")), enabled: false);
        disabled.IsConfigured.ShouldBeFalse();
        await Should.ThrowAsync<PythonServiceException>(() => disabled.ForecastAsync([1, 2, 3], 2, 0));
        (await disabled.GetStatusAsync()).IsConfigured.ShouldBeFalse();
        Client(new FakeHandler(_ => Json("{}")), baseUrl: "not a url").IsConfigured.ShouldBeFalse();
    }

    [Fact]
    public async Task Status_reports_the_version_when_the_service_answers_and_the_problem_when_it_does_not()
    {
        var reachable = await Client(new FakeHandler(_ => Json("{\"status\":\"ok\",\"version\":\"1.0.0\"}"))).GetStatusAsync();
        reachable.IsReachable.ShouldBeTrue();
        reachable.Version.ShouldBe("1.0.0");
        var down = await Client(new FakeHandler(_ => throw new HttpRequestException("refused"))).GetStatusAsync();
        down.IsConfigured.ShouldBeTrue();
        down.IsReachable.ShouldBeFalse();
        down.Message.ShouldContain("refused");
    }
}
