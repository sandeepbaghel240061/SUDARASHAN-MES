using System.Text.Json;
using MES.Domain.Machines;
using MES.MachineIntegration.Edge;

namespace MES.MachineIntegration.Drivers;

/// <summary>
/// Polls JSON documents over HTTP. Tag address: "relative/path#property.path"; tags with the same path share one
/// request per poll. Options: apiKeyHeader and apiKeyEnvironmentVariable (the key stays on the gateway computer).
/// Read-only.
/// </summary>
public sealed class RestDriver : IProtocolDriver
{
    private readonly EdgeConnectionDefinition _connection;
    private readonly HttpClient _httpClient;
    private readonly DriverOptions _options;
    private bool _isConnected;

    public RestDriver(EdgeConnectionDefinition connection, HttpClient httpClient)
    {
        _connection = connection;
        _httpClient = httpClient;
        _options = new DriverOptions(connection.OptionsJson);
    }

    public bool IsConnected => _isConnected;

    public Task ConnectAsync(CancellationToken cancellationToken)
    {
        // HTTP has no session; the first successful poll proves the device is reachable.
        _isConnected = true;
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<DriverReading>> ReadAsync(
        IReadOnlyList<EdgeTagDefinition> tags,
        CancellationToken cancellationToken)
    {
        var readings = new List<DriverReading>(tags.Count);
        var tagsByPath = tags.GroupBy(tag => JsonValuePath.Split(tag.Address).Source);
        foreach (var pathGroup in tagsByPath)
        {
            var url = BuildUrl(pathGroup.Key);
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            var apiKeyHeader = _options.GetString("apiKeyHeader");
            var apiKey = _options.GetSecretFromEnvironment("apiKeyEnvironmentVariable");
            if (!string.IsNullOrWhiteSpace(apiKeyHeader) && apiKey is not null)
            {
                request.Headers.TryAddWithoutValidation(apiKeyHeader, apiKey);
            }

            using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutSource.CancelAfter(_connection.TimeoutMilliseconds);
            string body;
            try
            {
                using var response = await _httpClient.SendAsync(request, timeoutSource.Token);
                if (!response.IsSuccessStatusCode)
                {
                    var timestamp = DateTimeOffset.UtcNow;
                    foreach (var tag in pathGroup)
                    {
                        readings.Add(DriverReading.Bad(tag.TagId, timestamp, $"HTTP {(int)response.StatusCode} from {url}"));
                    }
                    continue;
                }
                body = await response.Content.ReadAsStringAsync(timeoutSource.Token);
            }
            catch (Exception exception) when (exception is HttpRequestException
                || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
            {
                _isConnected = false;
                throw new DriverConnectionException($"Cannot reach {url}: {exception.Message}", exception);
            }

            var readAt = DateTimeOffset.UtcNow;
            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(body);
            }
            catch (JsonException)
            {
                foreach (var tag in pathGroup)
                {
                    readings.Add(DriverReading.Bad(tag.TagId, readAt, $"{url} did not return JSON."));
                }
                continue;
            }
            using (document)
            {
                foreach (var tag in pathGroup)
                {
                    var (_, propertyPath) = JsonValuePath.Split(tag.Address);
                    string? value;
                    if (propertyPath is null)
                    {
                        value = JsonValuePath.ToText(document.RootElement);
                    }
                    else
                    {
                        value = JsonValuePath.Read(document.RootElement, propertyPath);
                    }
                    if (value is null)
                    {
                        readings.Add(DriverReading.Bad(tag.TagId, readAt, $"No property {propertyPath} at {url}."));
                    }
                    else
                    {
                        readings.Add(new DriverReading(tag.TagId, value, TagQuality.Good, readAt));
                    }
                }
            }
        }
        return readings;
    }

    public Task WriteAsync(EdgeTagDefinition tag, string rawValue, CancellationToken cancellationToken)
    {
        throw new NotSupportedException("REST polling tags are read-only.");
    }

    public ValueTask DisposeAsync()
    {
        _httpClient.Dispose();
        return ValueTask.CompletedTask;
    }

    private string BuildUrl(string relativePath)
    {
        var baseUrl = _connection.Endpoint.TrimEnd('/');
        if (_connection.Port is { } port && Uri.TryCreate(baseUrl, UriKind.Absolute, out var baseUri) && baseUri.IsDefaultPort)
        {
            var builder = new UriBuilder(baseUri) { Port = port };
            baseUrl = builder.Uri.ToString().TrimEnd('/');
        }
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return baseUrl;
        }
        return baseUrl + "/" + relativePath.TrimStart('/');
    }
}
