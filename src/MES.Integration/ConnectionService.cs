using System.Net.Http.Headers;
using System.Text;
using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Integration;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Integration;

public interface IConnectionService
{
    Task<IReadOnlyList<ConnectionDto>> ListAsync(CancellationToken cancellationToken = default);
    Task<ConnectionDto> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ConnectionDto> CreateAsync(ConnectionRequest request, CancellationToken cancellationToken = default);
    Task<ConnectionDto> UpdateAsync(Guid id, ConnectionRequest request, CancellationToken cancellationToken = default);
    Task<ConnectionDto> SetActiveAsync(Guid id, bool active, CancellationToken cancellationToken = default);

    /// <summary>Calls the base address of the connection with its credentials and records whether it answered.</summary>
    Task<ConnectionTestResultDto> TestAsync(Guid id, CancellationToken cancellationToken = default);
}

/// <summary>Maintains the connections to external systems and tests them.</summary>
internal sealed class ConnectionService(
    IntegrationData data,
    IAccessGuard guard,
    IAuditTrail audit,
    IHttpClientFactory httpClientFactory) : IConnectionService
{
    public const string HttpClientName = "mes-integration";

    private IApplicationDbContext Db => data.Db;

    public async Task<IReadOnlyList<ConnectionDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Integration.Read, cancellationToken);
        var connections = await Db.IntegrationConnections
            .AsNoTracking()
            .OrderBy(connection => connection.Code)
            .ToListAsync(cancellationToken);
        var counts = await MessageCountsAsync(cancellationToken);
        var connectionDtos = new List<ConnectionDto>();
        foreach (var connection in connections)
        {
            counts.TryGetValue(connection.Id, out var connectionCounts);
            connectionDtos.Add(data.ToDto(connection, connectionCounts.Open, connectionCounts.Dead));
        }
        return connectionDtos;
    }

    public async Task<ConnectionDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Integration.Read, cancellationToken);
        var connection = await data.ConnectionAsync(id, cancellationToken);
        var counts = await MessageCountsAsync(cancellationToken);
        counts.TryGetValue(connection.Id, out var connectionCounts);
        return data.ToDto(connection, connectionCounts.Open, connectionCounts.Dead);
    }

    public async Task<ConnectionDto> CreateAsync(ConnectionRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Integration.Manage, cancellationToken);
        var connection = new IntegrationConnection(
            request.Code,
            request.Name,
            request.SystemType,
            request.Description,
            request.BaseUrl,
            request.AuthMode,
            request.AuthHeaderName,
            request.SecretName,
            request.TimeoutSeconds);
        IntegrationData.EnsureAddressAllowed(connection.BaseUrl, data.Options, nameof(request.BaseUrl));
        if (await Db.IntegrationConnections.AnyAsync(existing => existing.Code == connection.Code, cancellationToken))
        {
            throw new ConflictException($"A connection with code {connection.Code} already exists.");
        }
        Db.IntegrationConnections.Add(connection);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(IntegrationConnection),
            connection.Id.ToString(),
            $"Integration connection {connection.Code} created");
        await Db.SaveChangesAsync(cancellationToken);
        return data.ToDto(connection, 0, 0);
    }

    public async Task<ConnectionDto> UpdateAsync(
        Guid id,
        ConnectionRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Integration.Manage, cancellationToken);
        var connection = await data.ConnectionAsync(id, cancellationToken);
        if (request.Version is { } version)
        {
            Db.ExpectVersion(connection, version);
        }
        connection.Update(
            request.Name,
            request.SystemType,
            request.Description,
            request.BaseUrl,
            request.AuthMode,
            request.AuthHeaderName,
            request.SecretName,
            request.TimeoutSeconds);
        IntegrationData.EnsureAddressAllowed(connection.BaseUrl, data.Options, nameof(request.BaseUrl));
        await Db.SaveChangesAsync(cancellationToken);
        return await GetAsync(connection.Id, cancellationToken);
    }

    public async Task<ConnectionDto> SetActiveAsync(Guid id, bool active, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Integration.Manage, cancellationToken);
        var connection = await data.ConnectionAsync(id, cancellationToken);
        if (active)
        {
            connection.Activate();
        }
        else
        {
            connection.Deactivate();
        }
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(IntegrationConnection),
            connection.Id.ToString(),
            $"Integration connection {connection.Code} {(active ? "activated" : "deactivated")}");
        await Db.SaveChangesAsync(cancellationToken);
        return await GetAsync(connection.Id, cancellationToken);
    }

    public async Task<ConnectionTestResultDto> TestAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Integration.Manage, cancellationToken);
        var connection = await data.ConnectionAsync(id, cancellationToken);
        if (connection.BaseUrl is null)
        {
            throw new ValidationFailedException("baseUrl", "This connection has no base URL to test.");
        }
        IntegrationData.EnsureAddressAllowed(connection.BaseUrl, data.Options, "baseUrl");

        var result = await CallAsync(connection, cancellationToken);
        connection.RecordTest(result.Succeeded, result.Message, data.Now);
        await Db.SaveChangesAsync(cancellationToken);
        return result;
    }

    private async Task<ConnectionTestResultDto> CallAsync(
        IntegrationConnection connection,
        CancellationToken cancellationToken)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(connection.TimeoutSeconds));
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, connection.BaseUrl);
            var credentialProblem = ApplyCredentials(request, connection, data.ResolveSecret(connection.SecretName));
            if (credentialProblem is not null)
            {
                return new ConnectionTestResultDto(false, null, credentialProblem);
            }
            var client = httpClientFactory.CreateClient(HttpClientName);
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, linked.Token);
            var statusCode = (int)response.StatusCode;
            // Any answer below 500 proves that the other system is reachable; 401 and 403 also prove that the
            // address is right but the credentials are not accepted, which the message says.
            var message = statusCode switch
            {
                >= 200 and < 400 => $"Reachable (HTTP {statusCode}).",
                401 or 403 => $"Reachable, but the credentials were not accepted (HTTP {statusCode}).",
                < 500 => $"Reachable (HTTP {statusCode}); the address answered with an error for this request.",
                _ => $"The other system reported an error (HTTP {statusCode}).",
            };
            return new ConnectionTestResultDto(statusCode < 400, statusCode, message);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new ConnectionTestResultDto(false, null, $"No answer within {connection.TimeoutSeconds} seconds.");
        }
        catch (HttpRequestException exception)
        {
            return new ConnectionTestResultDto(false, null, $"Could not connect: {exception.Message}");
        }
    }

    /// <summary>Adds the credentials of the connection to a request. Returns a problem text when they are missing.</summary>
    internal static string? ApplyCredentials(HttpRequestMessage request, IntegrationConnection connection, string? secret)
    {
        if (connection.AuthMode == IntegrationAuthMode.None)
        {
            return null;
        }
        if (string.IsNullOrEmpty(secret))
        {
            return $"The secret '{connection.SecretName}' has no value in the host configuration (Integration:Secrets:{connection.SecretName}).";
        }
        switch (connection.AuthMode)
        {
            case IntegrationAuthMode.ApiKeyHeader:
                request.Headers.TryAddWithoutValidation(connection.AuthHeaderName!, secret);
                break;
            case IntegrationAuthMode.BearerToken:
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", secret);
                break;
            case IntegrationAuthMode.Basic:
                var encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes(secret));
                request.Headers.Authorization = new AuthenticationHeaderValue("Basic", encoded);
                break;
        }
        return null;
    }

    private async Task<Dictionary<Guid, (int Open, int Dead)>> MessageCountsAsync(CancellationToken cancellationToken)
    {
        var rows = await Db.IntegrationMessages
            .AsNoTracking()
            .Where(message => message.Status == IntegrationMessageStatus.Pending
                || message.Status == IntegrationMessageStatus.Failed
                || message.Status == IntegrationMessageStatus.DeadLetter)
            .GroupBy(message => new { message.ConnectionId, message.Status })
            .Select(group => new { group.Key.ConnectionId, group.Key.Status, Count = group.Count() })
            .ToListAsync(cancellationToken);
        var counts = new Dictionary<Guid, (int Open, int Dead)>();
        foreach (var row in rows)
        {
            counts.TryGetValue(row.ConnectionId, out var current);
            counts[row.ConnectionId] = row.Status == IntegrationMessageStatus.DeadLetter
                ? (current.Open, current.Dead + row.Count)
                : (current.Open + row.Count, current.Dead);
        }
        return counts;
    }
}
