using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using MES.Application.Abstractions;
using Microsoft.Extensions.Options;

namespace MES.Analytics;

/// <summary>Calls the Python analytics service over HTTP. The address and key come from the host configuration only.</summary>
internal sealed class PythonServiceClient(HttpClient httpClient, IOptions<AnalyticsOptions> options) : IPythonServiceClient
{
    public const string HttpClientName = "python-analytics";

    private PythonServiceOptions Settings => options.Value.PythonService;

    public bool IsConfigured => Settings.Enabled && Uri.TryCreate(Settings.BaseUrl, UriKind.Absolute, out _);

    public async Task<PythonServiceStatus> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
        {
            return new PythonServiceStatus(false, false, null, "Not configured (Analytics:PythonService).");
        }
        try
        {
            using var request = CreateRequest(HttpMethod.Get, "health");
            using var timeout = LinkedTimeout(cancellationToken);
            using var response = await httpClient.SendAsync(request, timeout.Token);
            if (!response.IsSuccessStatusCode)
            {
                return new PythonServiceStatus(true, false, null, $"The service answered {(int)response.StatusCode}.");
            }
            var health = await response.Content.ReadFromJsonAsync<HealthBody>(timeout.Token);
            return new PythonServiceStatus(true, true, health?.Version, "Reachable.");
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            return new PythonServiceStatus(true, false, null, $"Not reachable: {exception.Message}");
        }
    }

    public async Task<PythonForecastResult> ForecastAsync(
        IReadOnlyList<double> values,
        int horizon,
        int seasonLength,
        CancellationToken cancellationToken = default)
    {
        var body = await PostAsync<ForecastBody>(
            "v1/forecast",
            new { values, horizon, seasonLength },
            cancellationToken);
        return new PythonForecastResult(body.Forecast, body.Lower, body.Upper, body.Method ?? "python");
    }

    public async Task<PythonAnomalyResult> DetectAnomaliesAsync(
        IReadOnlyList<double> values,
        double threshold,
        CancellationToken cancellationToken = default)
    {
        var body = await PostAsync<AnomalyBody>("v1/anomalies", new { values, threshold }, cancellationToken);
        return new PythonAnomalyResult(body.Indexes, body.Scores, body.Threshold, body.Method ?? "python");
    }

    private async Task<TBody> PostAsync<TBody>(string path, object payload, CancellationToken cancellationToken)
    {
        if (!IsConfigured)
        {
            throw new PythonServiceException("The Python analytics service is not configured (Analytics:PythonService).");
        }
        try
        {
            using var request = CreateRequest(HttpMethod.Post, path);
            request.Content = JsonContent.Create(payload);
            using var timeout = LinkedTimeout(cancellationToken);
            using var response = await httpClient.SendAsync(request, timeout.Token);
            if (!response.IsSuccessStatusCode)
            {
                var errorText = await response.Content.ReadAsStringAsync(timeout.Token);
                if (errorText.Length > 300)
                {
                    errorText = errorText[..300];
                }
                throw new PythonServiceException($"The Python service answered {(int)response.StatusCode}: {errorText}");
            }
            return await response.Content.ReadFromJsonAsync<TBody>(timeout.Token)
                ?? throw new PythonServiceException("The Python service sent an empty answer.");
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            throw new PythonServiceException($"The Python service could not be used: {exception.Message}");
        }
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string path)
    {
        var baseAddress = new Uri(Settings.BaseUrl!.TrimEnd('/') + "/");
        var request = new HttpRequestMessage(method, new Uri(baseAddress, path));
        if (!string.IsNullOrEmpty(Settings.ApiKey))
        {
            request.Headers.TryAddWithoutValidation("X-Api-Key", Settings.ApiKey);
        }
        return request;
    }

    private CancellationTokenSource LinkedTimeout(CancellationToken cancellationToken)
    {
        var source = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        source.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(Settings.TimeoutSeconds, 1, 120)));
        return source;
    }

    private sealed record HealthBody(string? Version);

    private sealed record ForecastBody(
        List<double> Forecast,
        List<double> Lower,
        List<double> Upper,
        string? Method);

    private sealed record AnomalyBody(
        List<int> Indexes,
        List<double> Scores,
        double Threshold,
        string? Method);
}
