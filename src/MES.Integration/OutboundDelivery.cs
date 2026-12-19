using System.Security.Cryptography;
using System.Text;
using MES.Application.Abstractions;
using MES.Domain.Integration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MES.Integration;

public interface IOutboundDelivery
{
    /// <summary>Delivers the outbound messages that are due, for the current tenant (the caller sets the tenant).</summary>
    Task<DeliveryRoundResult> DeliverDueAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Sends due outbound messages to the external systems. Each message is a JSON body with these headers:
/// Idempotency-Key (the message id; the receiver can ignore a repeated delivery), X-Mes-Event, and, when the
/// connection names a secret, X-Mes-Signature = "sha256=" + HMAC-SHA256 of the body with that secret.
/// Messages about the same business object (one order) are delivered in the order they were created: a message
/// waits while an earlier one of the same object is still open.
/// </summary>
internal sealed class OutboundDelivery(
    IntegrationData data,
    IHttpClientFactory httpClientFactory,
    IOptions<IntegrationOptions> options,
    ILogger<OutboundDelivery> logger) : IOutboundDelivery
{
    private IApplicationDbContext Db => data.Db;

    public async Task<DeliveryRoundResult> DeliverDueAsync(CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        var now = data.Now;
        var dueMessages = await Db.IntegrationMessages
            .Where(message => message.Direction == IntegrationDirection.Outbound
                && (message.Status == IntegrationMessageStatus.Pending || message.Status == IntegrationMessageStatus.Failed)
                && message.NextAttemptAtUtc != null
                && message.NextAttemptAtUtc <= now)
            .OrderBy(message => message.ReceivedAtUtc)
            .Take(Math.Max(1, settings.DeliveryBatchSize))
            .ToListAsync(cancellationToken);
        if (dueMessages.Count == 0)
        {
            return new DeliveryRoundResult(0, 0, 0);
        }

        var connections = await Db.IntegrationConnections.ToDictionaryAsync(connection => connection.Id, cancellationToken);
        var flows = await Db.IntegrationFlows.ToDictionaryAsync(flow => flow.Id, cancellationToken);
        var delivered = 0;
        var failed = 0;
        var deadLettered = 0;
        var blockedKeys = new HashSet<string>();

        foreach (var message in dueMessages)
        {
            var orderingKey = $"{message.ConnectionId}|{message.FlowId}|{message.BusinessKey}";
            if (message.BusinessKey is not null && (blockedKeys.Contains(orderingKey)
                || await HasEarlierOpenMessageAsync(message, cancellationToken)))
            {
                continue;
            }
            if (!connections.TryGetValue(message.ConnectionId, out var connection) || !connection.IsActive
                || message.FlowId is not { } flowId || !flows.TryGetValue(flowId, out var flow))
            {
                // The connection or flow was switched off or removed: keep the message for when it is back.
                continue;
            }

            message.BeginAttempt(now);
            var outcome = await SendAsync(connection, flow, message, settings, cancellationToken);
            if (outcome.Succeeded)
            {
                message.Succeed(outcome.StatusCode, null, data.Now);
                delivered++;
            }
            else
            {
                message.Fail(outcome.Error!, outcome.StatusCode, outcome.IsPermanent, settings.MaximumAttempts, data.Now);
                if (message.Status == IntegrationMessageStatus.DeadLetter)
                {
                    deadLettered++;
                    logger.LogWarning(
                        "Integration message {MessageId} for {BusinessKey} to {Connection} is a dead letter: {Error}",
                        message.Id,
                        message.BusinessKey,
                        connection.Code,
                        outcome.Error);
                }
                else
                {
                    failed++;
                }
                blockedKeys.Add(orderingKey);
            }
            await Db.SaveChangesAsync(cancellationToken);
        }
        return new DeliveryRoundResult(delivered, failed, deadLettered);
    }

    private async Task<bool> HasEarlierOpenMessageAsync(IntegrationMessage message, CancellationToken cancellationToken)
    {
        return await Db.IntegrationMessages.AnyAsync(
            other => other.Id != message.Id
                && other.ConnectionId == message.ConnectionId
                && other.FlowId == message.FlowId
                && other.Direction == IntegrationDirection.Outbound
                && other.BusinessKey == message.BusinessKey
                && other.ReceivedAtUtc < message.ReceivedAtUtc
                && (other.Status == IntegrationMessageStatus.Pending || other.Status == IntegrationMessageStatus.Failed),
            cancellationToken);
    }

    private async Task<SendOutcome> SendAsync(
        IntegrationConnection connection,
        IntegrationFlow flow,
        IntegrationMessage message,
        IntegrationOptions settings,
        CancellationToken cancellationToken)
    {
        if (connection.BaseUrl is null || flow.RelativeUrl is null)
        {
            return SendOutcome.Permanent("The connection has no base URL or the flow has no URL path.");
        }
        try
        {
            IntegrationData.EnsureAddressAllowed(connection.BaseUrl, settings, "baseUrl");
        }
        catch (MES.Application.Common.ValidationFailedException exception)
        {
            return SendOutcome.Permanent(string.Join(" ", exception.Errors.SelectMany(error => error.Value)));
        }

        var address = connection.BaseUrl + "/" + flow.RelativeUrl.TrimStart('/');
        using var request = new HttpRequestMessage(new HttpMethod(flow.HttpMethod), address)
        {
            Content = new StringContent(message.Payload, Encoding.UTF8, "application/json"),
        };
        request.Headers.TryAddWithoutValidation("Idempotency-Key", message.IdempotencyKey ?? message.Id.ToString());
        request.Headers.TryAddWithoutValidation("X-Mes-Event", message.EventType);
        var secret = data.ResolveSecret(connection.SecretName);
        var credentialProblem = ConnectionService.ApplyCredentials(request, connection, secret);
        if (credentialProblem is not null)
        {
            // Not permanent: the secret may be added to the configuration while the message waits.
            return SendOutcome.Retryable(credentialProblem, null);
        }
        if (!string.IsNullOrEmpty(secret))
        {
            request.Headers.TryAddWithoutValidation("X-Mes-Signature", "sha256=" + Sign(message.Payload, secret));
        }

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(connection.TimeoutSeconds));
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);
        try
        {
            var client = httpClientFactory.CreateClient(ConnectionService.HttpClientName);
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, linked.Token);
            var statusCode = (int)response.StatusCode;
            if (response.IsSuccessStatusCode)
            {
                return SendOutcome.Success(statusCode);
            }
            var error = $"The other system answered HTTP {statusCode}.";
            return IntegrationRetryPolicy.IsPermanentHttpFailure(statusCode)
                ? SendOutcome.Permanent(error, statusCode)
                : SendOutcome.Retryable(error, statusCode);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return SendOutcome.Retryable($"No answer within {connection.TimeoutSeconds} seconds.", null);
        }
        catch (HttpRequestException exception)
        {
            return SendOutcome.Retryable($"Could not connect: {exception.Message}", null);
        }
    }

    /// <summary>HMAC-SHA256 of the body, as lower-case hexadecimal text.</summary>
    public static string Sign(string body, string secret)
    {
        var keyBytes = Encoding.UTF8.GetBytes(secret);
        var bodyBytes = Encoding.UTF8.GetBytes(body);
        var hash = HMACSHA256.HashData(keyBytes, bodyBytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private sealed record SendOutcome(bool Succeeded, int? StatusCode, string? Error, bool IsPermanent)
    {
        public static SendOutcome Success(int statusCode) => new(true, statusCode, null, false);

        public static SendOutcome Permanent(string error, int? statusCode = null) => new(false, statusCode, error, true);

        public static SendOutcome Retryable(string error, int? statusCode) => new(false, statusCode, error, false);
    }
}
