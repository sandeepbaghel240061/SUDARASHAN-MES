using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using MES.MachineIntegration.Edge;
using Microsoft.Extensions.Options;

namespace MES.EdgeGateway;

/// <summary>Thrown when the MES rejects the gateway key (the gateway is disabled or the key was replaced).</summary>
public sealed class GatewayRejectedException(string message) : Exception(message);

/// <summary>The REST client the gateway uses to talk to the MES.</summary>
public interface IMesServerClient
{
    Task<EdgeConfigurationDocument> GetConfigurationAsync(CancellationToken cancellationToken);

    Task<EdgeUploadResponse> UploadAsync(EdgeUpload upload, CancellationToken cancellationToken);
}

public sealed class MesServerClient : IMesServerClient
{
    public static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    private readonly HttpClient _httpClient;

    public MesServerClient(HttpClient httpClient, IOptions<EdgeGatewayOptions> options)
    {
        _httpClient = httpClient;
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.ServerUrl))
        {
            throw new InvalidOperationException("EdgeGateway:ServerUrl is not configured.");
        }
        if (string.IsNullOrWhiteSpace(settings.GatewayKey))
        {
            throw new InvalidOperationException(
                "EdgeGateway:GatewayKey is not configured. Issue a key in the MES and set the environment variable EdgeGateway__GatewayKey.");
        }

        var serverUrl = settings.ServerUrl;
        if (!serverUrl.EndsWith('/'))
        {
            serverUrl = serverUrl + "/";
        }
        _httpClient.BaseAddress = new Uri(serverUrl);
        _httpClient.Timeout = TimeSpan.FromSeconds(settings.HttpTimeoutSeconds);
        _httpClient.DefaultRequestHeaders.Remove(EdgeProtocol.KeyHeader);
        _httpClient.DefaultRequestHeaders.Add(EdgeProtocol.KeyHeader, settings.GatewayKey);
    }

    public async Task<EdgeConfigurationDocument> GetConfigurationAsync(CancellationToken cancellationToken)
    {
        using var response = await _httpClient.GetAsync(EdgeProtocol.ConfigurationPath, cancellationToken);
        await EnsureAcceptedAsync(response, cancellationToken);
        var document = await response.Content.ReadFromJsonAsync<EdgeConfigurationDocument>(JsonOptions, cancellationToken);
        if (document is null)
        {
            throw new InvalidOperationException("The MES returned an empty configuration.");
        }
        return document;
    }

    public async Task<EdgeUploadResponse> UploadAsync(EdgeUpload upload, CancellationToken cancellationToken)
    {
        using var response = await _httpClient.PostAsJsonAsync(EdgeProtocol.UploadPath, upload, JsonOptions, cancellationToken);
        await EnsureAcceptedAsync(response, cancellationToken);
        var result = await response.Content.ReadFromJsonAsync<EdgeUploadResponse>(JsonOptions, cancellationToken);
        if (result is null)
        {
            throw new InvalidOperationException("The MES returned an empty upload response.");
        }
        return result;
    }

    private static async Task EnsureAcceptedAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            throw new GatewayRejectedException($"The MES rejected the gateway key ({(int)response.StatusCode}). {body}");
        }
        throw new HttpRequestException($"The MES answered {(int)response.StatusCode}: {body}", null, response.StatusCode);
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        jsonOptions.Converters.Add(new JsonStringEnumConverter());
        return jsonOptions;
    }
}
