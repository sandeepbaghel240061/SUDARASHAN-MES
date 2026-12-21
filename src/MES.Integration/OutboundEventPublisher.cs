using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using MES.Application.Abstractions;
using MES.Domain.Integration;
using MES.Domain.Production;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Integration;

/// <summary>
/// Turns production events into outbound messages. For every active outbound flow of the event's kind (on an
/// active connection) one message is added to the caller's unit of work (outbox). The document uses the MES names
/// (see the field lists below) and is then translated with the field list of the flow.
/// Order status: orderNumber, externalReference, status, type, productCode, plantCode, quantity, goodQuantity,
/// scrapQuantity, reworkQuantity, progressPercent, plannedStart, dueDate, actualStart, actualEnd, reason, changedAtUtc.
/// Confirmation: confirmationId, orderNumber, externalReference, operationNumber, goodQuantity, scrapQuantity,
/// reworkQuantity, scrapReason, laborMinutes, isFinal, isReversal, confirmedBy, confirmedAtUtc.
/// </summary>
internal sealed class OutboundEventPublisher(
    IApplicationDbContext dbContext,
    IClock clock) : IOutboundEventPublisher
{
    public async Task OrderChangedAsync(ProductionOrder order, string reason, CancellationToken cancellationToken = default)
    {
        var flows = await ActiveOutboundFlowsAsync(IntegrationEntityType.ProductionOrderStatus, cancellationToken);
        if (flows.Count == 0)
        {
            return;
        }
        var productCode = await dbContext.Products
            .AsNoTracking()
            .Where(product => product.Id == order.ProductId)
            .Select(product => product.Code)
            .FirstOrDefaultAsync(cancellationToken);
        var plantCode = await dbContext.Plants
            .AsNoTracking()
            .Where(plant => plant.Id == order.PlantId)
            .Select(plant => plant.Code)
            .FirstOrDefaultAsync(cancellationToken);

        var document = new JsonObject
        {
            ["orderNumber"] = order.Number,
            ["externalReference"] = order.ExternalReference,
            ["status"] = order.Status.ToString(),
            ["type"] = order.Type.ToString(),
            ["productCode"] = productCode,
            ["plantCode"] = plantCode,
            ["quantity"] = order.Quantity,
            ["goodQuantity"] = order.GoodQuantity,
            ["scrapQuantity"] = order.ScrapQuantity,
            ["reworkQuantity"] = order.ReworkQuantity,
            ["progressPercent"] = order.ProgressPercent,
            ["plannedStart"] = order.PlannedStart,
            ["dueDate"] = order.DueDate,
            ["actualStart"] = order.ActualStart,
            ["actualEnd"] = order.ActualEnd,
        };
        // Same content as the last message about this order: nothing new for the other system.
        var contentHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(document.ToJsonString()))).ToLowerInvariant();
        document["reason"] = reason;
        document["changedAtUtc"] = clock.UtcNow;
        await AddMessagesAsync(
            flows,
            IntegrationEntityType.ProductionOrderStatus,
            "production.order.changed",
            order.Number,
            document,
            contentHash,
            cancellationToken);
    }

    public async Task ConfirmationReportedAsync(
        ProductionOrder order,
        ProductionConfirmation confirmation,
        CancellationToken cancellationToken = default)
    {
        var flows = await ActiveOutboundFlowsAsync(IntegrationEntityType.ProductionConfirmation, cancellationToken);
        if (flows.Count == 0)
        {
            return;
        }
        var document = new JsonObject
        {
            ["confirmationId"] = confirmation.Id,
            ["orderNumber"] = order.Number,
            ["externalReference"] = order.ExternalReference,
            ["operationNumber"] = confirmation.OperationNumber,
            ["goodQuantity"] = confirmation.GoodQuantity,
            ["scrapQuantity"] = confirmation.ScrapQuantity,
            ["reworkQuantity"] = confirmation.ReworkQuantity,
            ["scrapReason"] = confirmation.ScrapReason,
            ["laborMinutes"] = confirmation.LaborMinutes,
            ["isFinal"] = confirmation.IsFinal,
            ["isReversal"] = confirmation.IsReversal,
            ["confirmedBy"] = confirmation.ConfirmedBy,
            ["confirmedAtUtc"] = confirmation.ConfirmedAtUtc,
        };
        await AddMessagesAsync(
            flows,
            IntegrationEntityType.ProductionConfirmation,
            "production.confirmation.reported",
            order.Number,
            document,
            null,
            cancellationToken);
    }

    private async Task<IReadOnlyList<IntegrationFlow>> ActiveOutboundFlowsAsync(
        IntegrationEntityType entityType,
        CancellationToken cancellationToken)
    {
        var activeConnectionIds = dbContext.IntegrationConnections
            .Where(connection => connection.IsActive)
            .Select(connection => connection.Id);
        return await dbContext.IntegrationFlows
            .Include(flow => flow.Fields)
            .Where(flow => flow.IsActive
                && flow.Direction == IntegrationDirection.Outbound
                && flow.EntityType == entityType
                && activeConnectionIds.Contains(flow.ConnectionId))
            .ToListAsync(cancellationToken);
    }

    private async Task AddMessagesAsync(
        IReadOnlyList<IntegrationFlow> flows,
        IntegrationEntityType entityType,
        string eventType,
        string businessKey,
        JsonObject document,
        string? contentHash,
        CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        foreach (var flow in flows)
        {
            if (contentHash is not null && await IsRepeatAsync(flow, businessKey, contentHash, cancellationToken))
            {
                continue;
            }
            var definitions = flow.Fields.OrderBy(field => field.Sequence).Select(field => field.ToDefinition()).ToList();
            var mapping = FieldMapper.Map(document, definitions);
            // A required field that is empty (for example no ERP reference yet) makes the message undeliverable; it is
            // still written, as a dead letter, so that a person sees it and the production action is never blocked.
            var message = IntegrationMessage.CreateOutbound(
                flow.ConnectionId,
                flow.Id,
                entityType,
                eventType,
                businessKey,
                mapping.Document.ToJsonString(new JsonSerializerOptions()),
                now,
                contentHash);
            if (!mapping.IsValid)
            {
                message.BeginAttempt(now);
                message.Fail(string.Join(" ", mapping.Errors), null, true, IntegrationRetryPolicy.DefaultMaximumAttempts, now);
            }
            dbContext.IntegrationMessages.Add(message);
        }
    }

    private async Task<bool> IsRepeatAsync(
        IntegrationFlow flow,
        string businessKey,
        string contentHash,
        CancellationToken cancellationToken)
    {
        var pendingInThisUnitOfWork = dbContext.IntegrationMessages.Local
            .Where(message => message.FlowId == flow.Id && message.BusinessKey == businessKey)
            .OrderByDescending(message => message.ReceivedAtUtc)
            .FirstOrDefault();
        if (pendingInThisUnitOfWork is not null)
        {
            return pendingInThisUnitOfWork.ContentHash == contentHash;
        }
        var latestHash = await dbContext.IntegrationMessages
            .AsNoTracking()
            .Where(message => message.FlowId == flow.Id
                && message.BusinessKey == businessKey
                && message.Status != IntegrationMessageStatus.Discarded)
            .OrderByDescending(message => message.ReceivedAtUtc)
            .Select(message => message.ContentHash)
            .FirstOrDefaultAsync(cancellationToken);
        return latestHash == contentHash;
    }
}
