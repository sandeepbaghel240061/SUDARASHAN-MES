using MES.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace MES.Production;

/// <summary>Builds DTOs, resolving codes and names in a few batched queries.</summary>
internal sealed class ProductionMapper(ProductionData data)
{
    public async Task<OrderDto> OrderAsync(ProductionOrder productionOrder, CancellationToken cancellationToken)
    {
        var dbContext = data.Db;
        var product = await dbContext.Products
            .AsNoTracking()
            .Where(existingProduct => existingProduct.Id == productionOrder.ProductId)
            .Select(existingProduct => new { existingProduct.Code, existingProduct.Name })
            .FirstAsync(cancellationToken);
        var variant = productionOrder.ProductVariantId is { } variantId
            ? await dbContext.Products
                .AsNoTracking()
                .SelectMany(existingProduct => existingProduct.Variants)
                .Where(productVariant => productVariant.Id == variantId)
                .Select(productVariant => productVariant.Code)
                .FirstOrDefaultAsync(cancellationToken) : null;
        var plant = await dbContext.Plants
            .AsNoTracking()
            .Where(existingPlant => existingPlant.Id == productionOrder.PlantId)
            .Select(existingPlant => existingPlant.Code)
            .FirstAsync(cancellationToken);
        var line = productionOrder.ProductionLineId is { } lineId ? await dbContext.ProductionLines
            .AsNoTracking()
            .Where(productionLine => productionLine.Id == lineId)
            .Select(productionLine => productionLine.Code)
            .FirstOrDefaultAsync(cancellationToken) : null;
        var routing = await dbContext.Routings
            .AsNoTracking()
            .Where(existingRouting => existingRouting.Id == productionOrder.RoutingId)
            .Select(existingRouting => new
            {
                existingRouting.Code,
                Rev = existingRouting.Revisions
                    .Where(routingRevision => routingRevision.Id == productionOrder.RoutingRevisionId)
                    .Select(routingRevision => routingRevision.RevisionCode)
                    .FirstOrDefault()
            })
            .FirstAsync(cancellationToken);
        string? bomLabel = null;
        if (productionOrder.BomId is { } bomId)
        {
            var bom = await dbContext.Boms
                .AsNoTracking()
                .Where(existingBom => existingBom.Id == bomId)
                .Select(existingBom => new
                {
                    existingBom.Name,
                    existingBom.Usage,
                    Rev = existingBom.Revisions
                        .Where(bomRevision => bomRevision.Id == productionOrder.BomRevisionId)
                        .Select(bomRevision => bomRevision.RevisionCode)
                        .FirstOrDefault()
                })
                .FirstAsync(cancellationToken);
            bomLabel = $"{bom.Name} ({bom.Usage}) rev {bom.Rev}";
        }
        var customer = productionOrder.CustomerId is { } componentId ? await dbContext.Customers
            .AsNoTracking()
            .Where(existingCustomer => existingCustomer.Id == componentId)
            .Select(existingCustomer => existingCustomer.Code)
            .FirstOrDefaultAsync(cancellationToken) : null;
        var unitCodes = await data.UomCodesAsync(cancellationToken);

        var relatedIds = new[]
        {
            productionOrder.ParentOrderId,
            productionOrder.MergedIntoOrderId,
            productionOrder.ReworkOfOrderId
        }.Where(optionalId => optionalId is not null)
            .Select(optionalId => optionalId!.Value)
            .ToList();
        var related = await dbContext.ProductionOrders
            .AsNoTracking()
            .Where(existingProductionOrder => relatedIds.Contains(existingProductionOrder.Id)
                || existingProductionOrder.ParentOrderId == productionOrder.Id
                || existingProductionOrder.MergedIntoOrderId == productionOrder.Id
                || existingProductionOrder.ReworkOfOrderId == productionOrder.Id)
            .Select(existingProductionOrder => new
            {
                existingProductionOrder.Id,
                existingProductionOrder.Number,
                existingProductionOrder.Status,
                existingProductionOrder.Quantity,
                existingProductionOrder.ParentOrderId,
                existingProductionOrder.MergedIntoOrderId,
                existingProductionOrder.ReworkOfOrderId
            })
            .ToListAsync(cancellationToken);
        string? NumberOf(Guid? id) => id is null ? null : related.FirstOrDefault(row => row.Id == id)?.Number;
        var relatedDtos = related.Select(row => new RelatedOrderDto(row.Id, row.Number,
            row.Id == productionOrder.ParentOrderId ? "Split from"
                : row.Id == productionOrder.MergedIntoOrderId ? "Merged into"
                : row.Id == productionOrder.ReworkOfOrderId ? "Rework of"
                : row.ParentOrderId == productionOrder.Id ? "Split off"
                : row.MergedIntoOrderId == productionOrder.Id ? "Merged in"
                : "Rework order", row.Status, row.Quantity)).ToList();

        var operations = await OperationsAsync(productionOrder, cancellationToken);
        var materialIds = productionOrder.Components
            .Select(orderComponent => orderComponent.MaterialId)
            .Distinct()
            .ToList();
        var materials = await dbContext.Materials
            .AsNoTracking()
            .Where(material => materialIds.Contains(material.Id))
            .ToDictionaryAsync(
                material => material.Id,
                material => new { material.Code, material.Name },
                cancellationToken);
        var components = productionOrder.Components
            .OrderBy(orderComponent => orderComponent.OperationNumber)
            .ThenBy(orderComponent => orderComponent.ItemNumber)
            .Select(orderComponent => new OrderComponentDto(
                orderComponent.Id,
                orderComponent.ItemNumber,
                orderComponent.MaterialId,
                materials.GetValueOrDefault(orderComponent.MaterialId)?.Code ?? "?",
                materials.GetValueOrDefault(orderComponent.MaterialId)?.Name ?? "?",
                orderComponent.Category,
                orderComponent.RequiredQuantity,
                orderComponent.ConsumedQuantity,
                orderComponent.OpenQuantity,
                unitCodes.GetValueOrDefault(orderComponent.UomId, "?"),
                orderComponent.OperationNumber,
                orderComponent.IsBackflushed,
                orderComponent.IsCritical))
            .ToList();
        var confirmations = await ConfirmationsAsync(
            productionOrder.Confirmations,
            new Dictionary<Guid, (string, string?)> { [productionOrder.Id] = (productionOrder.Number, product.Code) },
            cancellationToken);

        return new OrderDto(
            productionOrder.Id,
            productionOrder.Number,
            productionOrder.Type,
            productionOrder.Mode,
            productionOrder.Status,
            productionOrder.StatusReason,
            productionOrder.ProductId,
            product.Code,
            product.Name,
            productionOrder.ProductVariantId,
            variant,
            productionOrder.PlantId,
            plant,
            productionOrder.ProductionLineId,
            line,
            productionOrder.BomId,
            productionOrder.BomRevisionId,
            bomLabel,
            productionOrder.RoutingId,
            productionOrder.RoutingRevisionId,
            $"{routing.Code} rev {routing.Rev}",
            productionOrder.Quantity,
            productionOrder.UomId,
            unitCodes.GetValueOrDefault(productionOrder.UomId, "?"),
            productionOrder.Priority,
            productionOrder.PlannedStart,
            productionOrder.DueDate,
            productionOrder.ScheduledStart,
            productionOrder.ScheduledEnd,
            productionOrder.ActualStart,
            productionOrder.ActualEnd,
            productionOrder.BatchNumber,
            productionOrder.CustomerId,
            customer,
            productionOrder.ExternalReference,
            productionOrder.OverDeliveryTolerancePercent,
            productionOrder.Notes,
            productionOrder.ParentOrderId,
            NumberOf(productionOrder.ParentOrderId),
            productionOrder.MergedIntoOrderId,
            NumberOf(productionOrder.MergedIntoOrderId),
            productionOrder.ReworkOfOrderId,
            NumberOf(productionOrder.ReworkOfOrderId),
            productionOrder.GoodQuantity,
            productionOrder.ScrapQuantity,
            productionOrder.ReworkQuantity,
            productionOrder.ReworkOpenQuantity,
            productionOrder.OpenQuantity,
            productionOrder.ProgressPercent,
            operations,
            components,
            confirmations.OrderByDescending(confirmationDto => confirmationDto.ConfirmedAtUtc).ToList(),
            productionOrder.Events
                .OrderByDescending(orderEvent => orderEvent.OccurredAtUtc)
                .ThenByDescending(orderEvent => orderEvent.Id)
                .Select(orderEvent => new OrderEventDto(
                    orderEvent.Kind,
                    orderEvent.OccurredAtUtc,
                    orderEvent.Actor,
                    orderEvent.Message,
                    orderEvent.OperationNumber))
                .ToList(),
            relatedDtos,
            productionOrder.CreatedAtUtc,
            productionOrder.CreatedBy,
            productionOrder.Version,
            productionOrder.Source);
    }

    public async Task<List<OrderOperationDto>> OperationsAsync(
        ProductionOrder productionOrder,
        CancellationToken cancellationToken)
    {
        var workCenterCodes = await data.WorkCenterCodesAsync(
            productionOrder.Operations.Select(orderOperation => orderOperation.WorkCenterId),
            cancellationToken);
        var machines = await data.MachineCodesAsync(
            productionOrder.Operations.SelectMany(orderOperation => new[]
            {
                orderOperation.MachineId,
                orderOperation.AssignedMachineId
            }),
            cancellationToken);
        var operators = await data.OperatorNamesAsync(
            productionOrder.Operations.Select(orderOperation => orderOperation.AssignedOperatorId),
            cancellationToken);
        return productionOrder.Operations
            .OrderBy(orderOperation => orderOperation.OperationNumber)
            .Select(orderOperation => new OrderOperationDto(
                orderOperation.Id,
                orderOperation.OperationNumber,
                orderOperation.Name,
                orderOperation.Description,
                orderOperation.Type,
                orderOperation.Status,
                orderOperation.Predecessors,
                orderOperation.WorkCenterId,
                Code(workCenterCodes, orderOperation.WorkCenterId),
                orderOperation.MachineId,
                Code(machines, orderOperation.MachineId),
                orderOperation.AssignedMachineId,
                Code(machines, orderOperation.AssignedMachineId),
                orderOperation.AssignedOperatorId,
                Code(operators, orderOperation.AssignedOperatorId),
                orderOperation.DispatchSequence,
                orderOperation.SetupTimeSeconds,
                orderOperation.CycleTimeSeconds,
                orderOperation.BaseQuantity,
                Math.Round(orderOperation.DurationSeconds(productionOrder.Quantity), 0),
                orderOperation.LaborCount,
                orderOperation.SkillCode,
                orderOperation.IsReportingPoint,
                orderOperation.WorkInstructions,
                Math.Round(productionOrder.InputQuantity(orderOperation), 6),
                orderOperation.GoodQuantity,
                orderOperation.ScrapQuantity,
                orderOperation.ReworkQuantity,
                productionOrder.WipQuantity(orderOperation),
                orderOperation.ScheduledStart,
                orderOperation.ScheduledEnd,
                orderOperation.ActualStart,
                orderOperation.ActualEnd,
                orderOperation.DocumentCode))
            .ToList();
    }

    public async Task<List<ConfirmationDto>> ConfirmationsAsync(
        IEnumerable<ProductionConfirmation> source,
        IReadOnlyDictionary<Guid, (string Number, string? ProductCode)> orders,
        CancellationToken cancellationToken,
        IReadOnlyDictionary<Guid, string>? operationNames = null)
    {
        var list = source.ToList();
        var workCenterCodes = await data.WorkCenterCodesAsync(
            list.Select(productionConfirmation => productionConfirmation.WorkCenterId),
            cancellationToken);
        var machines = await data.MachineCodesAsync(
            list.Select(productionConfirmation => productionConfirmation.MachineId),
            cancellationToken);
        var operators = await data.OperatorNamesAsync(
            list.Select(productionConfirmation => productionConfirmation.OperatorId),
            cancellationToken);
        if (operationNames is null)
        {
            var operationIds = list
                .Select(productionConfirmation => productionConfirmation.OperationId)
                .Distinct()
                .ToList();
            operationNames = await data.Db.ProductionOrders
                .AsNoTracking()
                .SelectMany(productionOrder => productionOrder.Operations)
                .Where(orderOperation => operationIds.Contains(orderOperation.Id))
                .ToDictionaryAsync(
                    orderOperation => orderOperation.Id,
                    orderOperation => orderOperation.Name,
                    cancellationToken);
        }
        return list
            .Select(productionConfirmation => new ConfirmationDto(
                productionConfirmation.Id,
                productionConfirmation.ProductionOrderId,
                orders.TryGetValue(productionConfirmation.ProductionOrderId, out var on) ? on.Number : "?",
                productionConfirmation.OperationNumber,
                operationNames.GetValueOrDefault(productionConfirmation.OperationId),
                Code(workCenterCodes, productionConfirmation.WorkCenterId),
                productionConfirmation.GoodQuantity,
                productionConfirmation.ScrapQuantity,
                productionConfirmation.ReworkQuantity,
                productionConfirmation.ScrapReason,
                Code(operators, productionConfirmation.OperatorId),
                Code(machines, productionConfirmation.MachineId),
                productionConfirmation.LaborMinutes,
                productionConfirmation.IsFinal,
                productionConfirmation.Comment,
                productionConfirmation.ConfirmedBy,
                productionConfirmation.ConfirmedAtUtc,
                productionConfirmation.ReversalOfId,
                productionConfirmation.IsReversed,
                orders.TryGetValue(productionConfirmation.ProductionOrderId, out var operation)
                    ? operation.ProductCode
                    : null))
            .ToList();
    }

    /// <summary>Dispatch rows for operations of loaded orders (with operations).</summary>
    public async Task<List<DispatchItemDto>> DispatchItemsAsync(
        IEnumerable<(ProductionOrder Order, OrderOperation Op)> rows,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var list = rows.ToList();
        var products = await data.ProductsAsync(
            list.Select(orderAndOperation => orderAndOperation.Order.ProductId),
            cancellationToken);
        var workCenterCodes = await data.WorkCenterCodesAsync(
            list.Select(orderAndOperation => orderAndOperation.Op.WorkCenterId),
            cancellationToken);
        var machines = await data.MachineCodesAsync(
            list.Select(orderAndOperation => orderAndOperation.Op.AssignedMachineId),
            cancellationToken);
        var operators = await data.OperatorNamesAsync(
            list.Select(orderAndOperation => orderAndOperation.Op.AssignedOperatorId),
            cancellationToken);
        var unitCodes = await data.UomCodesAsync(cancellationToken);
        return list.Select(orderAndOperation =>
        {
            var (productionOrder, orderOperation) = orderAndOperation;
            var productInfo = products.GetValueOrDefault(productionOrder.ProductId);
            var late = (productionOrder.DueDate is { } dueDate && dueDate < now)
                || (orderOperation.ScheduledEnd is { } scheduledEnd
                    && scheduledEnd < now
                    && orderOperation.Status is not (OperationStatus.Completed or OperationStatus.Skipped));
            return new DispatchItemDto(
                productionOrder.Id,
                productionOrder.Number,
                productionOrder.Status,
                productionOrder.Priority,
                productionOrder.ProductId,
                productInfo.Code ?? "?",
                productInfo.Name ?? "?",
                productionOrder.BatchNumber,
                productionOrder.DueDate,
                orderOperation.Id,
                orderOperation.OperationNumber,
                orderOperation.Name,
                orderOperation.Status,
                orderOperation.WorkCenterId,
                Code(workCenterCodes, orderOperation.WorkCenterId),
                orderOperation.DispatchSequence,
                orderOperation.AssignedMachineId,
                Code(machines, orderOperation.AssignedMachineId),
                orderOperation.AssignedOperatorId,
                Code(operators, orderOperation.AssignedOperatorId),
                productionOrder.Quantity,
                Math.Round(productionOrder.InputQuantity(orderOperation), 6),
                orderOperation.GoodQuantity,
                orderOperation.ScrapQuantity,
                orderOperation.ReworkQuantity,
                productionOrder.WipQuantity(orderOperation),
                unitCodes.GetValueOrDefault(productionOrder.UomId, "?"),
                orderOperation.ScheduledStart,
                orderOperation.ScheduledEnd,
                orderOperation.ActualStart,
                Math.Round(
                    orderOperation.DurationSeconds(Math.Max(
                        0,
                        productionOrder.Quantity - orderOperation.ProcessedQuantity)),
                    0),
                orderOperation.WorkInstructions,
                late,
                productionOrder.Mode,
                productionOrder.Status == OrderStatus.OnHold,
                orderOperation.DocumentCode);
        }).ToList();
    }

    private static string? Code(IReadOnlyDictionary<Guid, string> map, Guid? id)
    {
        return id is { } idValue && map.TryGetValue(idValue, out var code) ? code : null;
    }
}
