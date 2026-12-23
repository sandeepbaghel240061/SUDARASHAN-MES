using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MES.Domain.Deployment;
using Microsoft.Extensions.Options;

namespace MES.Deployment;

/// <summary>The other installation refused a request or could not be reached.</summary>
public sealed class DeploymentTransportException(string message) : Exception(message);

/// <summary>Talks to the API of another MES installation: sends packages, asks it to deploy them and reports deployments.</summary>
internal interface IPackageTransport
{
    /// <summary>Hands the package file over. Returns the id the other installation gave the package.</summary>
    Task<Guid> SendPackageAsync(DeploymentEnvironment target, PackageFile file, CancellationToken cancellationToken);

    /// <summary>Asks the other installation to deploy a package it received, on its own environment.</summary>
    Task DeployOnRemoteAsync(DeploymentEnvironment target, Guid remotePackageId, DeploymentOptions options, CancellationToken cancellationToken);

    /// <summary>Tells the primary installation that a package was deployed here.</summary>
    Task NotifyPrimaryAsync(DeploymentEnvironment primary, DeploymentNotificationRequest notification, CancellationToken cancellationToken);
}

internal sealed class HttpPackageTransport(IHttpClientFactory httpClientFactory, IOptions<DeploymentSettings> settings) : IPackageTransport
{
    public const string HttpClientName = "gpm-transport";

    /// <summary>The name the other installation understands as "your own environment".</summary>
    public const string LocalEnvironmentAlias = "LOCAL";

    public async Task<Guid> SendPackageAsync(DeploymentEnvironment target, PackageFile file, CancellationToken cancellationToken)
    {
        using var response = await PostAsync(target, "api/v1/deployment/packages/receive", file, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        using var document = JsonDocument.Parse(body);
        if (document.RootElement.TryGetProperty("id", out var idElement) && idElement.TryGetGuid(out var remotePackageId))
        {
            return remotePackageId;
        }
        throw new DeploymentTransportException($"{target.Code} accepted the package but did not return its id.");
    }

    public async Task DeployOnRemoteAsync(DeploymentEnvironment target, Guid remotePackageId, DeploymentOptions options, CancellationToken cancellationToken)
    {
        var request = new DeployRequest(
            remotePackageId,
            LocalEnvironmentAlias,
            options.WithDependencies,
            options.OverwriteLocalChanges,
            options.AllowOlderOverNewer,
            null,
            options.Comment);
        using var response = await PostAsync(target, "api/v1/deployment/actions/deploy", request, cancellationToken);
    }

    public async Task NotifyPrimaryAsync(DeploymentEnvironment primary, DeploymentNotificationRequest notification, CancellationToken cancellationToken)
    {
        using var response = await PostAsync(primary, "api/v1/deployment/notifications", notification, cancellationToken);
    }

    private async Task<HttpResponseMessage> PostAsync<T>(DeploymentEnvironment target, string relativePath, T body, CancellationToken cancellationToken)
    {
        if (target.Address is null)
        {
            throw new DeploymentTransportException($"Environment {target.Code} has no address.");
        }
        var token = target.SecretName is { } secretName && settings.Value.Secrets.TryGetValue(secretName, out var secretValue)
            ? secretValue
            : throw new DeploymentTransportException($"The secret '{target.SecretName}' for {target.Code} is not set in the server configuration (Deployment:Secrets).");
        var client = httpClientFactory.CreateClient(HttpClientName);
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(new Uri(target.Address.TrimEnd('/') + "/"), relativePath))
        {
            Content = JsonContent.Create(body),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            throw new DeploymentTransportException($"{target.Code} could not be reached: {exception.Message}");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new DeploymentTransportException($"{target.Code} did not answer in time.");
        }
        if (!response.IsSuccessStatusCode)
        {
            var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
            response.Dispose();
            var shortText = errorText.Length > 300 ? errorText[..300] : errorText;
            throw new DeploymentTransportException($"{target.Code} answered {(int)response.StatusCode}: {shortText}");
        }
        return response;
    }
}
