using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MES.GlobalProcessManager.Services;

/// <summary>The MES API refused a request or could not be reached. The message is meant for the user.</summary>
public sealed class MesApiException(string message, HttpStatusCode? statusCode = null) : Exception(message)
{
    public HttpStatusCode? StatusCode { get; } = statusCode;
}

internal sealed record SignInRequestBody(string UserName, string Password, string? MfaCode);

internal sealed record TokenResponseBody(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAtUtc,
    bool MustChangePassword);

/// <summary>
/// Calls the MES API on behalf of the signed-in user. Every Global Process Manager feature goes through here, so
/// the application has exactly the permissions of the user and nothing more.
/// </summary>
public sealed class GpmApiClient(IHttpClientFactory httpClientFactory, GpmSession session)
{
    public const string HttpClientName = "MesApi";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public async Task SignInAsync(string userName, string password, string? mfaCode, CancellationToken cancellationToken = default)
    {
        var response = await SendAsync(
            HttpMethod.Post,
            "api/v1/auth/login",
            new SignInRequestBody(userName, password, string.IsNullOrWhiteSpace(mfaCode) ? null : mfaCode.Trim()),
            requiresSignIn: false,
            cancellationToken);
        var tokens = await ReadAsync<TokenResponseBody>(response, cancellationToken);
        await session.SignInAsync(userName, tokens.AccessToken, tokens.RefreshToken, tokens.AccessTokenExpiresAtUtc);
    }

    /// <summary>The permissions of the signed-in user, used to hide buttons the user cannot use.</summary>
    public Task<List<string>> PermissionsOfCurrentUserAsync(CancellationToken cancellationToken = default)
        => GetAsync<List<string>>("auth/permissions", cancellationToken);

    public Task<TResult> GetAsync<TResult>(string path, CancellationToken cancellationToken = default)
        => SendAsync<TResult>(HttpMethod.Get, path, null, cancellationToken);

    public async Task<TResult> SendAsync<TResult>(HttpMethod method, string path, object? body, CancellationToken cancellationToken = default)
    {
        var response = await SendAsync(method, "api/v1/" + path, body, requiresSignIn: true, cancellationToken);
        return await ReadAsync<TResult>(response, cancellationToken);
    }

    /// <summary>For calls that answer with no content.</summary>
    public async Task SendAsync(HttpMethod method, string path, object? body, CancellationToken cancellationToken = default)
    {
        var response = await SendAsync(method, "api/v1/" + path, body, requiresSignIn: true, cancellationToken);
        response.Dispose();
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string path,
        object? body,
        bool requiresSignIn,
        CancellationToken cancellationToken)
    {
        if (requiresSignIn && !session.IsSignedIn)
        {
            throw new MesApiException("Sign in first.", HttpStatusCode.Unauthorized);
        }
        var response = await SendOnceAsync(method, path, body, requiresSignIn, cancellationToken);
        if (response.StatusCode == HttpStatusCode.Unauthorized && requiresSignIn && await TryRefreshAsync(cancellationToken))
        {
            response.Dispose();
            response = await SendOnceAsync(method, path, body, requiresSignIn, cancellationToken);
        }
        if (!response.IsSuccessStatusCode)
        {
            var message = await ProblemMessageAsync(response, cancellationToken);
            var statusCode = response.StatusCode;
            response.Dispose();
            throw new MesApiException(message, statusCode);
        }
        return response;
    }

    private async Task<HttpResponseMessage> SendOnceAsync(
        HttpMethod method,
        string path,
        object? body,
        bool requiresSignIn,
        CancellationToken cancellationToken)
    {
        var httpClient = httpClientFactory.CreateClient(HttpClientName);
        using var request = new HttpRequestMessage(method, path);
        if (requiresSignIn)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        }
        if (body is not null)
        {
            request.Content = new StringContent(JsonSerializer.Serialize(body, JsonOptions), Encoding.UTF8, "application/json");
        }
        try
        {
            return await httpClient.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            throw new MesApiException($"The MES API could not be reached ({exception.Message}). Check MesApi:BaseUrl.");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new MesApiException("The MES API did not answer in time.");
        }
    }

    private async Task<bool> TryRefreshAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(session.RefreshToken))
        {
            return false;
        }
        try
        {
            using var response = await SendOnceAsync(
                HttpMethod.Post,
                "api/v1/auth/refresh",
                new { RefreshToken = session.RefreshToken },
                requiresSignIn: false,
                cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                await session.SignOutAsync();
                return false;
            }
            var tokens = await ReadAsync<TokenResponseBody>(response, cancellationToken);
            await session.UpdateTokensAsync(tokens.AccessToken, tokens.RefreshToken, tokens.AccessTokenExpiresAtUtc);
            return true;
        }
        catch (MesApiException)
        {
            return false;
        }
    }

    private static async Task<TResult> ReadAsync<TResult>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        using (response)
        {
            var result = await response.Content.ReadFromJsonAsync<TResult>(JsonOptions, cancellationToken);
            return result ?? throw new MesApiException("The MES API returned an empty answer.");
        }
    }

    private static async Task<string> ProblemMessageAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var text = await response.Content.ReadAsStringAsync(cancellationToken);
            using var document = JsonDocument.Parse(text);
            var root = document.RootElement;
            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
            {
                foreach (var field in errors.EnumerateObject())
                {
                    if (field.Value.ValueKind == JsonValueKind.Array && field.Value.GetArrayLength() > 0)
                    {
                        return field.Value[0].GetString() ?? "The request is not valid.";
                    }
                }
            }
            if (root.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String)
            {
                return detail.GetString()!;
            }
            if (root.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String)
            {
                return title.GetString()!;
            }
        }
        catch (JsonException)
        {
            // Not a problem document: fall through to the status text.
        }
        return response.StatusCode switch
        {
            HttpStatusCode.Forbidden => "You do not have permission for this.",
            HttpStatusCode.Unauthorized => "Your session has ended. Sign in again.",
            HttpStatusCode.NotFound => "Not found.",
            _ => $"The MES API answered {(int)response.StatusCode} {response.ReasonPhrase}.",
        };
    }
}
