using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MES.OpcSimulator.Provisioning;

/// <summary>A small helper around <see cref="HttpClient"/> for the MES REST API: JSON in, JSON out, errors with the server's text.</summary>
public sealed class MesApiClient(HttpClient httpClient)
{
    public static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    public HttpClient HttpClient => httpClient;

    /// <summary>Signs in and keeps the access token for the following calls.</summary>
    public async Task LoginAsync(string userName, string password, CancellationToken cancellationToken)
    {
        using var response = await httpClient.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { userName, password },
            JsonOptions,
            cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions, cancellationToken);
        var token = body.GetProperty("accessToken").GetString();
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    public async Task<JsonElement> GetAsync(string path, CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync(path, cancellationToken);
        return await ReadAsync(response, cancellationToken);
    }

    public async Task<JsonElement> PostAsync(string path, object? body, CancellationToken cancellationToken)
    {
        using var response = await httpClient.PostAsJsonAsync(path, body, JsonOptions, cancellationToken);
        return await ReadAsync(response, cancellationToken);
    }

    public async Task<JsonElement> PutAsync(string path, object body, CancellationToken cancellationToken)
    {
        using var response = await httpClient.PutAsJsonAsync(path, body, JsonOptions, cancellationToken);
        return await ReadAsync(response, cancellationToken);
    }

    /// <summary>Like <see cref="PostAsync"/> but returns the status code instead of throwing, for steps that may be refused.</summary>
    public async Task<(bool IsSuccess, string Message)> TryPostAsync(
        string path,
        object? body,
        CancellationToken cancellationToken)
    {
        using var response = await httpClient.PostAsJsonAsync(path, body, JsonOptions, cancellationToken);
        var text = await response.Content.ReadAsStringAsync(cancellationToken);
        return (response.IsSuccessStatusCode, $"{(int)response.StatusCode} {text}");
    }

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        await EnsureSuccessAsync(response, cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NoContent || response.Content.Headers.ContentLength == 0)
        {
            return default;
        }
        return await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions, cancellationToken);
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }
        var text = await response.Content.ReadAsStringAsync(cancellationToken);
        var request = response.RequestMessage;
        throw new InvalidOperationException(
            $"The MES answered {(int)response.StatusCode} to {request?.Method} {request?.RequestUri?.PathAndQuery}: {text}");
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
