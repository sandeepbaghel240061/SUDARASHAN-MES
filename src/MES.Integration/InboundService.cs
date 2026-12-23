using System.Text.Json;
using System.Text.Json.Nodes;
using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Common;
using MES.Domain.Integration;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Integration;

public interface IInboundService
{
    /// <summary>
    /// Receives one JSON document from an external system (the caller signs in with a service account that has the
    /// integration.inbound permission). The document is stored first, then translated with the inbound flow of the
    /// connection (if any) and applied. Sending the same <paramref name="idempotencyKey"/> again returns the first
    /// result and changes nothing.
    /// </summary>
    Task<InboundResultDto> ReceiveAsync(
        string connectionCode,
        IntegrationEntityType entityType,
        string document,
        string? idempotencyKey,
        CancellationToken cancellationToken = default);
}

/// <summary>Applies a stored inbound message. Used when it arrives and when a person retries it.</summary>
internal interface IInboundProcessor
{
    /// <summary>Processes the message and returns it as it is stored afterwards.</summary>
    Task<IntegrationMessage> ProcessAsync(Guid messageId, CancellationToken cancellationToken = default);
}

internal sealed class InboundService(
    IntegrationData data,
    IAccessGuard guard,
    IInboundProcessor processor) : IInboundService
{
    private IApplicationDbContext Db => data.Db;

    public async Task<InboundResultDto> ReceiveAsync(
        string connectionCode,
        IntegrationEntityType entityType,
        string document,
        string? idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Integration.Inbound, cancellationToken);
        if (string.IsNullOrWhiteSpace(document))
        {
            throw new ValidationFailedException("document", "The document is empty.");
        }
        if (document.Length > data.Options.MaximumPayloadCharacters)
        {
            throw new ValidationFailedException("document", "The document is too large.");
        }
        JsonObject parsed;
        try
        {
            parsed = JsonNode.Parse(document) as JsonObject
                ?? throw new ValidationFailedException("document", "The document must be a JSON object.");
        }
        catch (JsonException exception)
        {
            throw new ValidationFailedException("document", $"The document is not valid JSON: {exception.Message}");
        }

        var normalizedCode = connectionCode.Trim().ToUpperInvariant();
        var connection = await Db.IntegrationConnections
            .FirstOrDefaultAsync(existing => existing.Code == normalizedCode, cancellationToken)
            ?? throw new NotFoundException("Connection", connectionCode);
        if (!connection.IsActive)
        {
            throw new ConflictException($"Connection {connection.Code} is not active.");
        }

        var cleanedKey = string.IsNullOrWhiteSpace(idempotencyKey) ? null : idempotencyKey.Trim();
        if (cleanedKey is not null)
        {
            var earlier = await Db.IntegrationMessages
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    existing => existing.ConnectionId == connection.Id
                        && existing.Direction == IntegrationDirection.Inbound
                        && existing.IdempotencyKey == cleanedKey,
                    cancellationToken);
            if (earlier is not null)
            {
                return new InboundResultDto(
                    earlier.Id,
                    earlier.Status,
                    earlier.ResultReference,
                    "This message was received before; nothing was changed.",
                    true);
            }
        }

        var flow = await Db.IntegrationFlows
            .AsNoTracking()
            .FirstOrDefaultAsync(
                existing => existing.ConnectionId == connection.Id
                    && existing.Direction == IntegrationDirection.Inbound
                    && existing.EntityType == entityType
                    && existing.IsActive,
                cancellationToken);
        var businessKey = BusinessKeyOf(entityType, parsed, await FlowFieldsAsync(flow, cancellationToken));
        var message = IntegrationMessage.CreateInbound(
            connection.Id,
            flow?.Id,
            entityType,
            businessKey,
            cleanedKey,
            document,
            data.Now);
        Db.IntegrationMessages.Add(message);
        await Db.SaveChangesAsync(cancellationToken);

        var processed = await processor.ProcessAsync(message.Id, cancellationToken);
        var resultText = processed.Status == IntegrationMessageStatus.Succeeded
            ? processed.ResultReference is null ? "Processed." : $"Processed: {processed.ResultReference}."
            : processed.ErrorMessage ?? "Not processed.";
        return new InboundResultDto(processed.Id, processed.Status, processed.ResultReference, resultText, false);
    }

    private async Task<IReadOnlyList<FieldDefinition>> FlowFieldsAsync(IntegrationFlow? flow, CancellationToken cancellationToken)
    {
        if (flow is null)
        {
            return [];
        }
        var fields = await Db.IntegrationFlows
            .AsNoTracking()
            .Where(existing => existing.Id == flow.Id)
            .SelectMany(existing => existing.Fields)
            .OrderBy(field => field.Sequence)
            .ToListAsync(cancellationToken);
        return fields.Select(field => field.ToDefinition()).ToList();
    }

    /// <summary>The business key is read from the translated document; a document that cannot be translated has none.</summary>
    private string? BusinessKeyOf(
        IntegrationEntityType entityType,
        JsonObject parsed,
        IReadOnlyList<FieldDefinition> fields)
    {
        var mapped = FieldMapper.Map(parsed, fields);
        var handlerKeyFieldName = entityType == IntegrationEntityType.Material ? "code" : "externalReference";
        var key = FieldMapper.FindText(mapped.Document, handlerKeyFieldName);
        return key is null ? null : (key.Length > 100 ? key[..100] : key);
    }
}

internal sealed class InboundProcessor(
    IntegrationData data,
    IEnumerable<IInboundHandler> handlers) : IInboundProcessor
{
    private IApplicationDbContext Db => data.Db;

    public async Task<IntegrationMessage> ProcessAsync(Guid messageId, CancellationToken cancellationToken = default)
    {
        var message = await Db.IntegrationMessages.FirstAsync(existing => existing.Id == messageId, cancellationToken);
        var failure = await TryApplyAsync(message, cancellationToken);
        if (failure is null)
        {
            await Db.SaveChangesAsync(cancellationToken);
            return message;
        }

        // The handler may have left half-finished changes behind: drop them, then record the failure on a fresh copy.
        Db.DiscardUnsavedChanges();
        var failedMessage = await Db.IntegrationMessages.FirstAsync(existing => existing.Id == messageId, cancellationToken);
        failedMessage.BeginAttempt(data.Now);
        failedMessage.FailInbound(failure.Message, data.Now);
        await Db.SaveChangesAsync(cancellationToken);
        if (failure.Exception is ForbiddenException or UnauthenticatedException)
        {
            // The sender must hear that it is not allowed to do this, not only read it in the log.
            throw failure.Exception;
        }
        return failedMessage;
    }

    private async Task<ProcessingFailure?> TryApplyAsync(IntegrationMessage message, CancellationToken cancellationToken)
    {
        try
        {
            message.BeginAttempt(data.Now);
            var handler = handlers.FirstOrDefault(candidate => candidate.EntityType == message.EntityType)
                ?? throw new DomainException($"{message.EntityType} cannot be received.");
            var fields = await FieldsOfFlowAsync(message.FlowId, cancellationToken);
            var source = JsonNode.Parse(message.Payload) as JsonObject
                ?? throw new DomainException("The stored document is not a JSON object.");
            var mapping = FieldMapper.Map(source, fields);
            if (!mapping.IsValid)
            {
                throw new ValidationFailedException("document", string.Join(" ", mapping.Errors));
            }
            var result = await handler.HandleAsync(mapping.Document, cancellationToken);
            message.Succeed(null, result.Reference, data.Now);
            return null;
        }
        catch (ValidationFailedException exception)
        {
            var details = string.Join(" ", exception.Errors.SelectMany(error => error.Value));
            return new ProcessingFailure(details, exception);
        }
        catch (Exception exception) when (exception is DomainException or ApplicationErrorException)
        {
            return new ProcessingFailure(exception.Message, exception);
        }
    }

    private async Task<IReadOnlyList<FieldDefinition>> FieldsOfFlowAsync(Guid? flowId, CancellationToken cancellationToken)
    {
        if (flowId is not { } id)
        {
            return [];
        }
        var fields = await Db.IntegrationFlows
            .AsNoTracking()
            .Where(flow => flow.Id == id)
            .SelectMany(flow => flow.Fields)
            .OrderBy(field => field.Sequence)
            .ToListAsync(cancellationToken);
        return fields.Select(field => field.ToDefinition()).ToList();
    }

    private sealed record ProcessingFailure(string Message, Exception Exception);
}
