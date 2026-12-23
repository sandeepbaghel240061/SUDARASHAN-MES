using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Integration;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MES.Integration;

/// <summary>Shared lookups and mapping of the integration services.</summary>
internal sealed class IntegrationData(
    IApplicationDbContext dbContext,
    IIntegrationSecrets secrets,
    IClock clock,
    IOptions<IntegrationOptions> options)
{
    public IApplicationDbContext Db => dbContext;

    public DateTimeOffset Now => clock.UtcNow;

    public IntegrationOptions Options => options.Value;

    public async Task<IntegrationConnection> ConnectionAsync(Guid connectionId, CancellationToken cancellationToken)
    {
        return await dbContext.IntegrationConnections
            .FirstOrDefaultAsync(connection => connection.Id == connectionId, cancellationToken)
            ?? throw new NotFoundException("Connection", connectionId);
    }

    public async Task<IntegrationFlow> FlowAsync(Guid flowId, CancellationToken cancellationToken)
    {
        return await dbContext.IntegrationFlows
            .Include(flow => flow.Fields)
            .FirstOrDefaultAsync(flow => flow.Id == flowId, cancellationToken)
            ?? throw new NotFoundException("Flow", flowId);
    }

    public ConnectionDto ToDto(IntegrationConnection connection, int openMessages, int deadMessages)
    {
        return new ConnectionDto(
            connection.Id,
            connection.Code,
            connection.Name,
            connection.SystemType,
            connection.Description,
            connection.BaseUrl,
            connection.AuthMode,
            connection.AuthHeaderName,
            connection.SecretName,
            connection.SecretName is not null && !string.IsNullOrEmpty(secrets.Find(connection.SecretName)),
            connection.TimeoutSeconds,
            connection.IsActive,
            connection.LastTestedAtUtc,
            connection.LastTestSucceeded,
            connection.LastTestMessage,
            openMessages,
            deadMessages,
            connection.Version);
    }

    public static FlowDto ToDto(IntegrationFlow flow, string connectionCode)
    {
        var fields = flow.Fields
            .OrderBy(field => field.Sequence)
            .Select(field => new FlowFieldDto(
                field.Sequence,
                field.SourcePath,
                field.TargetField,
                field.Transform,
                field.IsRequired,
                field.DefaultValue,
                field.LookupTable))
            .ToList();
        return new FlowDto(
            flow.Id,
            flow.ConnectionId,
            connectionCode,
            flow.Name,
            flow.Direction,
            flow.EntityType,
            flow.RelativeUrl,
            flow.HttpMethod,
            flow.IsActive,
            fields,
            flow.Version);
    }

    public static MessageSummaryDto ToSummary(IntegrationMessage message, string connectionCode)
    {
        return new MessageSummaryDto(
            message.Id,
            message.ConnectionId,
            connectionCode,
            message.Direction,
            message.EntityType,
            message.EventType,
            message.BusinessKey,
            message.Status,
            message.AttemptCount,
            message.ReceivedAtUtc,
            message.NextAttemptAtUtc,
            message.CompletedAtUtc,
            message.ResponseStatusCode,
            message.ErrorMessage,
            message.ResultReference);
    }

    /// <summary>
    /// Checks that the MES may call the address: http only when allowed, and only hosts on the allow-list when one is
    /// configured. Throws a validation error with the reason.
    /// </summary>
    public static void EnsureAddressAllowed(string? baseUrl, IntegrationOptions settings, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            return;
        }
        var address = new Uri(baseUrl);
        if (address.Scheme == Uri.UriSchemeHttp && !settings.AllowInsecureHttp)
        {
            throw new ValidationFailedException(
                fieldName,
                "Plain http:// is not allowed. Use https://, or set Integration:AllowInsecureHttp on a closed network.");
        }
        if (settings.AllowedHosts.Length > 0
            && !settings.AllowedHosts.Contains(address.Host, StringComparer.OrdinalIgnoreCase))
        {
            throw new ValidationFailedException(
                fieldName,
                $"The host '{address.Host}' is not on the list of allowed hosts (Integration:AllowedHosts).");
        }
    }

    public string? ResolveSecret(string? secretName)
    {
        return secrets.Find(secretName);
    }
}
