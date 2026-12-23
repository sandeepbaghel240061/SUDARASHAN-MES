using System.Net.Http.Json;
using System.Text.Json;
namespace MES.PerformanceTests.Scenarios;

/// <summary>
/// Machine-signal ingestion as an edge gateway does it: every request uploads a batch of tag values.
/// Needs a gateway key (--gateway-key or MES_PERF_GATEWAY_KEY) of a gateway that has at least one tag.
/// Use a test gateway: the values are written to the live machine history.
/// </summary>
public sealed class EdgeUploadScenario : LoadScenario
{
    private const string TagIdentifiersKey = "tagIdentifiers";
    private const string ConfigurationVersionKey = "configurationVersion";
    private const int SamplesPerBatch = 50;

    public override string Name => "edge-upload";

    public override string Description => "POST /api/v1/edge/upload with 50 tag values per batch (gateway key)";

    public override async Task<string?> PrepareAsync(LoadTestContext context, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(context.Options.GatewayKey))
        {
            return "no gateway key given (--gateway-key or MES_PERF_GATEWAY_KEY)";
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/edge/configuration");
        request.Headers.Add("X-Gateway-Key", context.Options.GatewayKey);
        using var response = await context.HttpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return $"the gateway configuration could not be read (HTTP {(int)response.StatusCode})";
        }

        var configuration = await response.Content.ReadFromJsonAsync<JsonElement>(LoadTestContext.JsonOptions, cancellationToken);
        var tagIdentifiers = new List<Guid>();
        foreach (var connection in configuration.GetProperty("connections").EnumerateArray())
        {
            foreach (var tag in connection.GetProperty("tags").EnumerateArray())
            {
                // Only numeric tags: boolean and text tags can trigger handshakes and production counting.
                var dataType = tag.GetProperty("dataType").GetString();
                var isNumeric = dataType is "Int16" or "UInt16" or "Int32" or "UInt32" or "Int64" or "Float32" or "Float64";
                if (isNumeric)
                {
                    tagIdentifiers.Add(tag.GetProperty("tagId").GetGuid());
                }
            }
        }

        if (tagIdentifiers.Count == 0)
        {
            return "the gateway has no numeric tags to upload values for";
        }

        context.State[TagIdentifiersKey] = tagIdentifiers;
        context.State[ConfigurationVersionKey] = configuration.GetProperty("configurationVersion").GetInt32();
        return null;
    }

    public override async Task ExecuteAsync(LoadTestContext context, CancellationToken cancellationToken)
    {
        var tagIdentifiers = (List<Guid>)context.State[TagIdentifiersKey];
        var configurationVersion = (int)context.State[ConfigurationVersionKey];
        var now = DateTimeOffset.UtcNow;

        var samples = new List<object>();
        for (var sampleIndex = 0; sampleIndex < SamplesPerBatch; sampleIndex++)
        {
            var tagIdentifier = tagIdentifiers[sampleIndex % tagIdentifiers.Count];
            samples.Add(new
            {
                tagId = tagIdentifier,
                value = (20 + sampleIndex % 10).ToString(),
                quality = "Good",
                timestampUtc = now.AddMilliseconds(-10 * (SamplesPerBatch - sampleIndex))
            });
        }

        var upload = new
        {
            batchId = Guid.NewGuid(),
            agentVersion = "performance-test",
            hostName = "perf",
            configurationVersion,
            bufferedSampleCount = 0,
            droppedSampleCount = 0,
            oldestBufferedSampleUtc = (DateTimeOffset?)null,
            samples,
            connections = Array.Empty<object>(),
            commandResults = Array.Empty<object>()
        };

        using var response = await context.SendTimedAsync(
            async token =>
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/edge/upload")
                {
                    Content = JsonContent.Create(upload, options: LoadTestContext.JsonOptions)
                };
                request.Headers.Add("X-Gateway-Key", context.Options.GatewayKey);
                return await context.HttpClient.SendAsync(request, token);
            },
            cancellationToken);
    }
}
