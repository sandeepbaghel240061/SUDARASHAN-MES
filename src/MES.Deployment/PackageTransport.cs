using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MES.Domain.Deployment;
using Microsoft.Extensions.Options;

namespace MES.Deployment;

/// <summary>The other installation refused a request or could not be reached.</summary>
public sealed class DeploymentTransportException(string message) : Exception(message);

/// <summary>Where and how to reach another service: its code (for messages), base address and secret name.</summary>
internal sealed record TransportTarget(string Code, string? Address, string? SecretName)
{
    public static TransportTarget Of(DeploymentEnvironment environment) => new(environment.Code, environment.Address, environment.SecretName);

    public static TransportTarget Of(ManagedService service) => new(service.Code, service.BaseAddress, service.SecretName);
}

/// <summary>What a health check of a service found.</summary>
internal sealed record ProbeResult(bool IsAlive, string? Version, string? Error, NodeInfoDto? NodeInfo);

/// <summary>Talks to the API of another MES installation: sends packages, asks it to deploy them and reports deployments.</summary>
internal interface IPackageTransport
{
    /// <summary>Hands the package file over. Returns the id the other installation gave the package.</summary>
    Task<Guid> SendPackageAsync(DeploymentEnvironment target, PackageFile file, CancellationToken cancellationToken);

    /// <summary>Asks the other installation to deploy a package it received, on its own environment.</summary>
    Task DeployOnRemoteAsync(DeploymentEnvironment target, Guid remotePackageId, DeploymentOptions options, CancellationToken cancellationToken);

    /// <summary>Tells the primary installation that a package was deployed here.</summary>
    Task NotifyPrimaryAsync(DeploymentEnvironment primary, DeploymentNotificationRequest notification, CancellationToken cancellationToken);

    /// <summary>Hands a package to a registered service (an MES API) and returns the id it gave the package.</summary>
    Task<Guid> SendPackageToServiceAsync(ManagedService service, PackageFile file, CancellationToken cancellationToken);

    /// <summary>Asks a registered service (an MES API) to deploy a package it received on its own system.</summary>
    Task DeployOnServiceAsync(ManagedService service, Guid remotePackageId, DeploymentOptions options, CancellationToken cancellationToken);

    /// <summary>Checks that the service answers and, for an MES API, reads its version and the builds it holds.</summary>
    Task<ProbeResult> ProbeAsync(ManagedService service, CancellationToken cancellationToken);
}

internal sealed class HttpPackageTransport(IHttpClientFactory httpClientFactory, IOptions<DeploymentSettings> settings) : IPackageTransport
{
    public const string HttpClientName = "gpm-transport";

    /// <summary>Header in which MES services tell their version.</summary>
    public const string VersionHeaderName = "X-Mes-Version";

    /// <summary>The name the other installation understands as "your own environment".</summary>
    public const string LocalEnvironmentAlias = "LOCAL";

    public Task<Guid> SendPackageAsync(DeploymentEnvironment target, PackageFile file, CancellationToken cancellationToken)
        => SendPackageAsync(TransportTarget.Of(target), file, cancellationToken);

    public Task<Guid> SendPackageToServiceAsync(ManagedService service, PackageFile file, CancellationToken cancellationToken)
        => SendPackageAsync(TransportTarget.Of(service), file, cancellationToken);

    private async Task<Guid> SendPackageAsync(TransportTarget target, PackageFile file, CancellationToken cancellationToken)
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

    public Task DeployOnRemoteAsync(DeploymentEnvironment target, Guid remotePackageId, DeploymentOptions options, CancellationToken cancellationToken)
        => DeployAsync(TransportTarget.Of(target), remotePackageId, options, cancellationToken);

    public Task DeployOnServiceAsync(ManagedService service, Guid remotePackageId, DeploymentOptions options, CancellationToken cancellationToken)
        => DeployAsync(TransportTarget.Of(service), remotePackageId, options, cancellationToken);

    private async Task DeployAsync(TransportTarget target, Guid remotePackageId, DeploymentOptions options, CancellationToken cancellationToken)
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
        using var response = await PostAsync(TransportTarget.Of(primary), "api/v1/deployment/notifications", notification, cancellationToken);
    }

    private async Task<HttpResponseMessage> PostAsync<T>(TransportTarget target, string relativePath, T body, CancellationToken cancellationToken)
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

    public async Task<ProbeResult> ProbeAsync(ManagedService service, CancellationToken cancellationToken)
    {
        var client = httpClientFactory.CreateClient(HttpClientName);
        client.Timeout = TimeSpan.FromSeconds(10);
        string? version = null;
        try
        {
            using var healthResponse = await client.GetAsync(new Uri(service.BaseAddress + service.HealthPath), cancellationToken);
            if (!healthResponse.IsSuccessStatusCode)
            {
                return new ProbeResult(false, null, $"The health address answered {(int)healthResponse.StatusCode}.", null);
            }
            if (healthResponse.Headers.TryGetValues(VersionHeaderName, out var headerValues))
            {
                version = headerValues.FirstOrDefault();
            }
        }
        catch (HttpRequestException exception)
        {
            return new ProbeResult(false, null, $"Could not be reached: {exception.Message}", null);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new ProbeResult(false, null, "Did not answer in time.", null);
        }

        // An MES API also tells the hub which builds it holds, when the hub has a token for it.
        if (!service.AcceptsPackages || service.SecretName is null || !settings.Value.Secrets.ContainsKey(service.SecretName))
        {
            return new ProbeResult(true, version, null, null);
        }
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(service.BaseAddress + "/api/v1/deployment/node-info"));
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.Value.Secrets[service.SecretName]);
            using var response = await client.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new ProbeResult(true, version, $"Alive, but its builds could not be read ({(int)response.StatusCode}).", null);
            }
            var nodeInfo = await response.Content.ReadFromJsonAsync<NodeInfoDto>(cancellationToken);
            return new ProbeResult(true, nodeInfo?.Version ?? version, null, nodeInfo);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            return new ProbeResult(true, version, $"Alive, but its builds could not be read: {exception.Message}", null);
        }
    }
}
