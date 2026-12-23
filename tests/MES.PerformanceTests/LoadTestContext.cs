using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MES.PerformanceTests;

/// <summary>Everything a scenario needs: the HTTP client, the access token and a way to time requests.</summary>
public sealed class LoadTestContext
{
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private LatencyStatistics? currentStatistics;

    public LoadTestContext(LoadTestOptions options, HttpClient httpClient)
    {
        Options = options;
        HttpClient = httpClient;
    }

    public LoadTestOptions Options { get; }

    public HttpClient HttpClient { get; }

    /// <summary>Scenarios keep what they looked up during preparation here.</summary>
    public Dictionary<string, object> State { get; } = new();

    /// <summary>Statistics of the scenario that is running. Null during preparation and warm-up discards.</summary>
    public void StartRecordingInto(LatencyStatistics? statistics)
    {
        currentStatistics = statistics;
    }

    public async Task<string> SignInAsync(CancellationToken cancellationToken)
    {
        var body = new { userName = Options.UserName, password = Options.Password };
        using var response = await HttpClient.PostAsJsonAsync("/api/v1/auth/login", body, JsonOptions, cancellationToken);
        response.EnsureSuccessStatusCode();
        var responseBody = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions, cancellationToken);
        var accessToken = responseBody.GetProperty("accessToken").GetString()!;
        HttpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return accessToken;
    }

    /// <summary>Sends a request, times it and records it. A status below 400 counts as success.</summary>
    public async Task<HttpResponseMessage> SendTimedAsync(
        Func<CancellationToken, Task<HttpResponseMessage>> sendRequest,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        HttpResponseMessage? response = null;
        var succeeded = false;
        var wasCancelled = false;
        try
        {
            response = await sendRequest(cancellationToken);
            // Read the body inside the timing: the client waits for it too.
            await response.Content.ReadAsByteArrayAsync(cancellationToken);
            succeeded = (int)response.StatusCode < 400;
            return response;
        }
        catch (OperationCanceledException)
        {
            // The run ended while the request was in flight. It says nothing about the system under test.
            wasCancelled = true;
            throw;
        }
        finally
        {
            stopwatch.Stop();
            if (!wasCancelled)
            {
                currentStatistics?.Record(stopwatch.Elapsed.TotalMilliseconds, succeeded);
            }
        }
    }

    public Task<HttpResponseMessage> GetTimedAsync(string url, CancellationToken cancellationToken)
    {
        return SendTimedAsync(token => HttpClient.GetAsync(url, token), cancellationToken);
    }

    public Task<HttpResponseMessage> PostTimedAsync<TBody>(string url, TBody body, CancellationToken cancellationToken)
    {
        return SendTimedAsync(token => HttpClient.PostAsJsonAsync(url, body, JsonOptions, token), cancellationToken);
    }
}
