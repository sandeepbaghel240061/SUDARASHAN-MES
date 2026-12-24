using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Common;
using MES.Domain.Engineering;
using MES.Domain.Production;
using MES.Domain.ReasonCodes;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MES.Production;

public interface IProductionOrderService
{
    Task<PagedResult<OrderSummaryDto>> ListAsync(
        PageRequest page,
        OrderListFilter filter,
        CancellationToken cancellationToken = default);

    Task<OrderDto> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<OrderSourceDto> PreviewSourceAsync(
        Guid productId,
        Guid plantId,
        Guid? variantId,
        Guid? lineId,
        decimal quantity,
        DateTimeOffset? at,
        CancellationToken cancellationToken = default);

    Task<OrderDto> CreateAsync(CreateOrderRequest request, CancellationToken cancellationToken = default);
    Task<OrderDto> UpdatePlanningAsync(Guid id, PlanningRequest request, CancellationToken cancellationToken = default);
    Task<OrderDto> ReleaseAsync(Guid id, CancellationToken cancellationToken = default);
    Task<OrderDto> ReleaseAsync(Guid id, ReleaseOrderRequest request, CancellationToken cancellationToken = default);
    Task<OrderDto> ReopenAsync(Guid id, string? reason, CancellationToken cancellationToken = default);
    Task<OrderDto> ChangePriorityAsync(Guid id, int priority, CancellationToken cancellationToken = default);
    Task<OrderDto> RescheduleAsync(Guid id, RescheduleOrderRequest request, CancellationToken cancellationToken = default);
    Task<BulkOrderResultDto> BulkActionAsync(BulkOrderActionRequest request, CancellationToken cancellationToken = default);
    Task<OrderDto> HoldAsync(Guid id, string? reason, CancellationToken cancellationToken = default, string? reasonCode = null);
    Task<OrderDto> ResumeAsync(Guid id, CancellationToken cancellationToken = default);
    Task<OrderDto> CancelAsync(Guid id, string? reason, CancellationToken cancellationToken = default, string? reasonCode = null);
    Task<OrderDto> SplitAsync(Guid id, decimal quantity, CancellationToken cancellationToken = default);
    Task<OrderDto> MergeAsync(Guid targetId, MergeRequest request, CancellationToken cancellationToken = default);
    Task<OrderDto> CompleteAsync(Guid id, string? shortCloseReason, CancellationToken cancellationToken = default, string? reasonCode = null);
    Task<OrderDto> CloseAsync(Guid id, CancellationToken cancellationToken = default);

    Task<OrderDto> CreateReworkOrderAsync(
        Guid id,
        ReworkOrderRequest request,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Production order management: creation from released routings and BOMs (selected automatically or chosen),
/// planning changes, release, hold and resume, cancellation, split and merge, completion (also short), closing,
/// and rework orders.
/// </summary>
internal sealed class ProductionOrderService(
    ProductionData data,
    ProductionMapper mapper,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock,
    IOutboundEventPublisher outboundEvents,
    IReasonCodeRecorder reasonCodeRecorder,
    IOrderReadinessService readinessService,
    ErpChangeContext erpChange,
    IOptions<ProductionOptions> productionOptions) : IProductionOrderService
{
    private IApplicationDbContext Db => data.Db;

    public async Task<PagedResult<OrderSummaryDto>> ListAsync(
        PageRequest page,
        OrderListFilter filter,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Read, cancellationToken);
        var productionOrderQuery = Db.ProductionOrders.AsNoTracking();
        if (filter.Status is { } orderStatus)
        {
            productionOrderQuery = productionOrderQuery.Where(productionOrder => productionOrder.Status == orderStatus);
        }
        if (filter.OpenOnly)
        {
            productionOrderQuery = productionOrderQuery.Where(
                productionOrder => productionOrder.Status != OrderStatus.Closed
                && productionOrder.Status != OrderStatus.Cancelled
                && productionOrder.Status != OrderStatus.Completed);
        }
        if (!filter.IncludeArchived)
        {
            productionOrderQuery = productionOrderQuery.Where(productionOrder => productionOrder.ArchivedAtUtc == null);
        }
        if (filter.Source is { } orderSource)
        {
            productionOrderQuery = productionOrderQuery.Where(productionOrder => productionOrder.Source == orderSource);
        }
        if (filter.LineId is { } lineId)
        {
            productionOrderQuery = productionOrderQuery.Where(productionOrder => productionOrder.ProductionLineId == lineId);
        }
        if (filter.MostUrgentPriority is { } mostUrgentPriority)
        {
            productionOrderQuery = productionOrderQuery.Where(productionOrder => productionOrder.Priority <= mostUrgentPriority);
        }
        if (filter.DueFrom is { } dueFrom)
        {
            productionOrderQuery = productionOrderQuery.Where(productionOrder => productionOrder.DueDate >= dueFrom);
        }
        if (filter.DueTo is { } dueTo)
        {
            productionOrderQuery = productionOrderQuery.Where(productionOrder => productionOrder.DueDate <= dueTo);
        }
        if (filter.OverdueOnly)
        {
            var overdueNow = clock.UtcNow;
            productionOrderQuery = productionOrderQuery.Where(
                productionOrder => productionOrder.DueDate < overdueNow
                && productionOrder.Status != OrderStatus.Completed
                && productionOrder.Status != OrderStatus.Closed
                && productionOrder.Status != OrderStatus.Cancelled);
        }
        if (filter.PlantId is { } plantId)
        {
            productionOrderQuery = productionOrderQuery.Where(productionOrder => productionOrder.PlantId == plantId);
        }
        if (filter.ProductId is { } productId)
        {
            productionOrderQuery = productionOrderQuery.Where(
                productionOrder => productionOrder.ProductId == productId);
        }
        var rows = from productionOrder in productionOrderQuery
                   join product in Db.Products on productionOrder.ProductId equals product.Id
                   join plant in Db.Plants on productionOrder.PlantId equals plant.Id
                   join unitOfMeasure in Db.UnitsOfMeasure on productionOrder.UomId equals unitOfMeasure.Id
                   join productionLine in Db.ProductionLines on productionOrder.ProductionLineId equals productionLine.Id into productionLines
                   from otherProductionLine in productionLines.DefaultIfEmpty()
                   select new
                   {
                       Order = productionOrder,
                       ProductCode = product.Code,
                       ProductName = product.Name,
                       PlantCode = plant.Code,
                       UomCode = unitOfMeasure.Code,
                       LineCode = otherProductionLine != null ? otherProductionLine.Code : null
                   };
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            rows = rows.Where(row => EF.Functions.Like(row.Order.Number, pattern, "\\")
                || EF.Functions.Like(row.ProductCode, pattern, "\\")
                || (row.Order.BatchNumber != null && EF.Functions.Like(row.Order.BatchNumber, pattern, "\\"))
                || (row.Order.ExternalReference != null
                    && EF.Functions.Like(row.Order.ExternalReference.ToUpper(), pattern, "\\")));
        }
        var total = await rows.CountAsync(cancellationToken);
        var pageRows = await rows
            .OrderBy(row => row.Order.Status == OrderStatus.Closed || row.Order.Status == OrderStatus.Cancelled)
            .ThenBy(row => row.Order.Priority)
            .ThenBy(row => row.Order.DueDate == null)
            .ThenBy(row => row.Order.DueDate)
            .ThenByDescending(row => row.Order.Number)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .ToListAsync(cancellationToken);
        var ids = pageRows.Select(pageRow => pageRow.Order.Id).ToList();
        var current = await Db.ProductionOrders
            .AsNoTracking()
            .Where(productionOrder => ids.Contains(productionOrder.Id))
            .SelectMany(productionOrder => productionOrder.Operations)
            .Where(orderOperation => orderOperation.Status == OperationStatus.Running
                || orderOperation.Status == OperationStatus.Paused
                || orderOperation.Status == OperationStatus.Ready)
            .Select(orderOperation => new
            {
                orderOperation.ProductionOrderId,
                orderOperation.OperationNumber,
                orderOperation.Name,
                orderOperation.Status
            })
            .ToListAsync(cancellationToken);
        var now = clock.UtcNow;
        return new PagedResult<OrderSummaryDto>(pageRows.Select(pageRow =>
        {
            var productionOrder = pageRow.Order;
            var currentOperation = current
                .Where(row => row.ProductionOrderId == productionOrder.Id)
                .OrderBy(row => row.Status == OperationStatus.Running ? 0
                    : row.Status == OperationStatus.Paused ? 1
                    : 2)
                .ThenBy(row => row.OperationNumber)
                .FirstOrDefault();
            var open = productionOrder.Status is not (OrderStatus.Completed or OrderStatus.Closed or OrderStatus.Cancelled);
            return new OrderSummaryDto(
                productionOrder.Id,
                productionOrder.Number,
                productionOrder.Type,
                productionOrder.Mode,
                productionOrder.Status,
                productionOrder.ProductId,
                pageRow.ProductCode,
                pageRow.ProductName,
                pageRow.PlantCode,
                pageRow.LineCode,
                productionOrder.Quantity,
                productionOrder.GoodQuantity,
                productionOrder.ScrapQuantity,
                pageRow.UomCode,
                productionOrder.Priority,
                productionOrder.PlannedStart,
                productionOrder.DueDate,
                productionOrder.ScheduledStart,
                productionOrder.ScheduledEnd,
                productionOrder.BatchNumber,
                productionOrder.ProgressPercent,
                open
                    && ((productionOrder.DueDate is { } dueDate && dueDate < now)
                        || (productionOrder.ScheduledEnd is { } scheduledEnd
                            && productionOrder.DueDate is { } dueDateValue
                            && scheduledEnd > dueDateValue)),
                currentOperation is null
                    ? null
                    : $"{currentOperation.OperationNumber} {currentOperation.Name} ({currentOperation.Status})",
                productionOrder.Source);
        }).ToList(), total, page.SafePage, page.SafePageSize);
    }

    public async Task<OrderDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Read, cancellationToken);
        return await mapper.OrderAsync(await data.LoadAsync(id, cancellationToken, tracking: false), cancellationToken);
    }

    public async Task<OrderSourceDto> PreviewSourceAsync(
        Guid productId,
        Guid plantId,
        Guid? variantId,
        Guid? lineId,
        decimal quantity,
        DateTimeOffset? at,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Read, cancellationToken);
        var product = await Db.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(existingProduct => existingProduct.Id == productId, cancellationToken)
            ?? throw new NotFoundException("Product", productId);
        var unitOfMeasureCode = await Db.UnitsOfMeasure
            .AsNoTracking()
            .Where(unitOfMeasure => unitOfMeasure.Id == product.BaseUomId)
            .Select(unitOfMeasure => unitOfMeasure.Code)
            .FirstAsync(cancellationToken);
        var when = at ?? clock.UtcNow;
        var routings = await data.RoutingsOfProductAsync(productId, cancellationToken);
        var boms = await data.BomsOfProductAsync(productId, cancellationToken);
        var routing = RoutingSelector.Select(
            routings.Where(existingRouting => existingRouting.Type != RoutingType.Rework),
            new RoutingSelectionCriteria(productId, when, plantId, lineId, null, variantId, quantity));
        var bom = SelectBom(boms, plantId, variantId, when);
        var explanation = routing is null
            ? "No released standard or alternate routing applies to this product, plant, line, variant, quantity and date. Release a routing first."
            : $"Routing {routing.Value.Routing.Code} rev {routing.Value.Revision.RevisionCode}" +
              (bom is null
                  ? "; no released BOM: the order will have no components."
                  : $"; BOM {bom.Value.Bom.Name} ({bom.Value.Bom.Usage}) rev {bom.Value.Revision.RevisionCode}.");
        return new OrderSourceDto(
            routing?.Routing.Id,
            routing is null ? null : $"{routing.Value.Routing.Code} rev {routing.Value.Revision.RevisionCode}",
            bom?.Bom.Id,
            bom is null ? null : $"{bom.Value.Bom.Name} ({bom.Value.Bom.Usage}) rev {bom.Value.Revision.RevisionCode}",
            explanation,
            product.BaseUomId,
            unitOfMeasureCode,
            routings
                .Where(
                    existingRouting => existingRouting.Revisions.Any(
                        routingRevision => routingRevision.IsEffectiveAt(when)))
                .OrderBy(existingRouting => existingRouting.Code)
                .Select(existingRouting => new LookupItem(
                    existingRouting.Id,
                    existingRouting.Code,
                    $"{existingRouting.Name} ({existingRouting.Type})"))
                .ToList(),
            boms
                .Where(existingBom => existingBom.Revisions.Any(bomRevision => bomRevision.IsEffectiveAt(when)))
                .OrderBy(existingBom => existingBom.Usage)
                .Select(existingBom => new LookupItem(existingBom.Id, existingBom.Usage.ToString(), existingBom.Name))
                .ToList());
    }

    /// <summary>Manufacturing BOM first, then production, assembly, batch and finally the engineering BOM.</summary>
    private static (Bom Bom, BomRevision Revision)? SelectBom(
        IReadOnlyCollection<Bom> boms,
        Guid plantId,
        Guid? variantId,
        DateTimeOffset at)
    {
        foreach (var usage in new[]
        {
            BomUsage.Manufacturing,
            BomUsage.Production,
            BomUsage.Assembly,
            BomUsage.Batch,
            BomUsage.Engineering
        })
        {
            if (BomSelector.Select(boms, usage, plantId, variantId, at) is { } pick)
            {
                return pick;
            }
        }
        return null;
    }

    public async Task<OrderDto> CreateAsync(CreateOrderRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Plan, cancellationToken);
        if (request.Source == OrderSource.Erp)
        {
            if (!erpChange.IsActive)
            {
                throw new ValidationFailedException(
                    nameof(request.Source),
                    "Only the inbound ERP flow can create an order as an ERP order. Orders created here are MES orders.");
            }
        }
        var product = await Db.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(existingProduct => existingProduct.Id == request.ProductId, cancellationToken)
            ?? throw new NotFoundException("Product", request.ProductId);
        if (!product.IsActive)
        {
            throw new ValidationFailedException(nameof(request.ProductId), $"Product {product.Code} is inactive.");
        }
        if (!await Db.Plants.AnyAsync(plant => plant.Id == request.PlantId && plant.IsActive, cancellationToken))
        {
            throw new ValidationFailedException(nameof(request.PlantId), "Select an active plant.");
        }
        if (productionOptions.Value.RequireProductionLine && request.ProductionLineId is null)
        {
            throw new ValidationFailedException(
                nameof(request.ProductionLineId),
                "Every production order is assigned to exactly one production line. Choose the line for this order.");
        }
        if (request.ProductionLineId is { } line
            && await data.PlantOfLineAsync(line, cancellationToken) != request.PlantId)
        {
            throw new ValidationFailedException(
                nameof(request.ProductionLineId),
                "The production line does not belong to the plant.");
        }
        if (request.ProductVariantId is { } productVariantId && !await Db.Products
            .AsNoTracking()
            .Where(existingProduct => existingProduct.Id == request.ProductId)
            .SelectMany(existingProduct => existingProduct.Variants)
            .AnyAsync(productVariant => productVariant.Id == productVariantId, cancellationToken))
        {
            throw new ValidationFailedException(
                nameof(request.ProductVariantId),
                "The variant does not belong to the product.");
        }
        var uomId = request.UomId ?? product.BaseUomId;
        if (uomId != product.BaseUomId)
        {
            throw new ValidationFailedException(
                nameof(request.UomId),
                "Orders are planned in the product's base unit of measure.");
        }
        if (request.CustomerId is { } customerId
            && !await Db.Customers.AnyAsync(customer => customer.Id == customerId, cancellationToken))
        {
            throw new ValidationFailedException(nameof(request.CustomerId), "Customer not found.");
        }

        var now = clock.UtcNow;
        var at = request.PlannedStart ?? now;
        Routing routing;
        RoutingRevision routingRevision;
        if (request.RoutingId is { } roleId)
        {
            routing = await data.LoadRoutingAsync(roleId, cancellationToken);
            routingRevision = routing.EffectiveRevision(at)
                ?? throw new ValidationFailedException(
                    nameof(request.RoutingId),
                    $"Routing {routing.Code} has no released revision effective on {at:yyyy-MM-dd}.");
        }
        else
        {
            var pick = RoutingSelector.Select(
                (await data.RoutingsOfProductAsync(
                    request.ProductId,
                    cancellationToken)).Where(existingRouting => existingRouting.Type != RoutingType.Rework),
                new RoutingSelectionCriteria(
                    request.ProductId,
                    at,
                    request.PlantId,
                    request.ProductionLineId,
                    null,
                    request.ProductVariantId,
                    request.Quantity))
                       ?? throw new ValidationFailedException(
                           nameof(request.RoutingId),
                           $"No released routing applies to product {product.Code} in this plant on {at:yyyy-MM-dd}.");
            (routing, routingRevision) = pick;
        }
        Bom? bom = null;
        BomRevision? bomRevision = null;
        var boms = await data.BomsOfProductAsync(request.ProductId, cancellationToken);
        if (request.BomId is { } bomId)
        {
            bom = boms.FirstOrDefault(existingBom => existingBom.Id == bomId)
                ?? throw new ValidationFailedException(
                    nameof(request.BomId),
                    "The BOM is not an active BOM of the product.");
            bomRevision = bom.EffectiveRevision(at)
                ?? throw new ValidationFailedException(
                    nameof(request.BomId),
                    $"The BOM has no released revision effective on {at:yyyy-MM-dd}.");
        }
        else if (SelectBom(boms, request.PlantId, request.ProductVariantId, at) is { } selectedBom)
        {
            (bom, bomRevision) = selectedBom;
        }

        var number = await data.NextNumberAsync(
            request.Mode is ManufacturingMode.Batch or ManufacturingMode.Process ? "BO" : "PO",
            cancellationToken);
        var header = new ProductionOrderHeader(
            OrderType.Standard,
            request.Mode,
            request.ProductId,
            request.ProductVariantId,
            request.PlantId,
            request.ProductionLineId,
            request.Quantity,
            uomId,
            request.Priority,
            request.PlannedStart,
            request.DueDate,
            request.BatchNumber,
            request.CustomerId,
            request.ExternalReference,
            request.OverDeliveryTolerancePercent,
            request.Notes,
            request.Source);
        var order = ProductionOrder.Create(
            number,
            header,
            routing,
            routingRevision,
            bom,
            bomRevision,
            now,
            guard.ActorName);
        if (request.Release)
        {
            order.Release(now, guard.ActorName);
        }
        Db.ProductionOrders.Add(order);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(ProductionOrder),
            order.Id.ToString(),
            $"Production order {order.Number} created for {product.Code}, {order.Quantity:0.###} units" + (request.Release
                ? " and released"
                : ""));
        await outboundEvents.OrderChangedAsync(order, "created", cancellationToken);
        await Db.SaveChangesAsync(cancellationToken);
        return await mapper.OrderAsync(order, cancellationToken);
    }

    public async Task<OrderDto> UpdatePlanningAsync(
        Guid id,
        PlanningRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Plan, cancellationToken);
        var order = await data.LoadAsync(id, cancellationToken);
        if (request.Version is { } version)
        {
            Db.ExpectVersion(order, version);
        }
        if (productionOptions.Value.RequireProductionLine && request.ProductionLineId is null)
        {
            throw new ValidationFailedException(
                nameof(request.ProductionLineId),
                "Every production order is assigned to exactly one production line; the line cannot be removed.");
        }
        if (request.ProductionLineId is { } line
            && await data.PlantOfLineAsync(line, cancellationToken) != order.PlantId)
        {
            throw new ValidationFailedException(
                nameof(request.ProductionLineId),
                "The production line does not belong to the order's plant.");
        }
        order.UpdatePlanning(
            new ProductionOrderPlanning(
                request.Priority,
                request.PlannedStart,
                request.DueDate,
                request.ProductionLineId,
                request.BatchNumber,
                request.OverDeliveryTolerancePercent,
                request.Notes),
            clock.UtcNow,
            guard.ActorName,
            await IsChangeFromErpAsync(order, cancellationToken));
        return await SaveAsync(order, null, cancellationToken);
    }

    public Task<OrderDto> ReleaseAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return ReleaseAsync(id, new ReleaseOrderRequest(), cancellationToken);
    }

    /// <summary>
    /// Releases the order after the readiness check. Blocking findings (equipment down, calibration, tools) stop the
    /// release unless a supervisor gives an override reason; material shortages stop it only when the request
    /// requires material availability.
    /// </summary>
    public async Task<OrderDto> ReleaseAsync(
        Guid id,
        ReleaseOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Plan, cancellationToken);
        var readiness = await readinessService.CheckAsync(id, request.RequireMaterialAvailability, cancellationToken);
        var overrideReason = string.IsNullOrWhiteSpace(request.OverrideReason) ? null : request.OverrideReason.Trim();
        if (!readiness.CanRelease)
        {
            if (overrideReason is null)
            {
                var problems = readiness.Items
                    .Where(item => item.Severity == ReadinessSeverity.Blocking)
                    .Select(item => item.Message);
                throw new DomainException(
                    $"Order {readiness.OrderNumber} is not ready for release: {string.Join(" ", problems)} "
                    + "A supervisor can release it anyway by giving an override reason.");
            }
            await guard.DemandAsync(Permissions.Production.Supervise, cancellationToken);
        }
        var order = await data.LoadAsync(id, cancellationToken);
        RequireLine(order, "released");
        order.Release(clock.UtcNow, guard.ActorName, readiness.CanRelease ? null : overrideReason);
        return await SaveAsync(order, "released", cancellationToken);
    }

    public Task<OrderDto> ReopenAsync(Guid id, string? reason, CancellationToken cancellationToken = default)
    {
        return ActAsync(
            id,
            Permissions.Production.Supervise,
            (productionOrder, now, actor) => productionOrder.Reopen(reason ?? "", now, actor),
            "reopened",
            cancellationToken);
    }

    public Task<OrderDto> ChangePriorityAsync(Guid id, int priority, CancellationToken cancellationToken = default)
    {
        return ActAsync(
            id,
            Permissions.Production.Plan,
            (productionOrder, now, actor) => productionOrder.ChangePriority(priority, now, actor),
            $"priority changed to {priority}",
            cancellationToken);
    }

    /// <summary>Releasing and rescheduling need the line the order runs on (one order, one line).</summary>
    private void RequireLine(ProductionOrder order, string action)
    {
        if (productionOptions.Value.RequireProductionLine && order.ProductionLineId is null)
        {
            throw new MES.Domain.Common.DomainException(
                $"Order {order.Number} cannot be {action}: it has no production line. Assign exactly one production line in the planning of the order first.");
        }
    }

    public async Task<OrderDto> RescheduleAsync(Guid id, RescheduleOrderRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Plan, cancellationToken);
        var order = await data.LoadAsync(id, cancellationToken);
        RequireLine(order, "rescheduled");
        order.Reschedule(
            request.PlannedStart,
            request.DueDate,
            request.Reason,
            clock.UtcNow,
            guard.ActorName,
            await IsChangeFromErpAsync(order, cancellationToken));
        return await SaveAsync(order, "rescheduled", cancellationToken);
    }

    /// <summary>
    /// The dates and the quantity of an ERP order belong to the ERP. A change counts as coming from the ERP only
    /// while the inbound ERP flow is running (see <see cref="ErpChangeContext"/>).
    /// </summary>
    private Task<bool> IsChangeFromErpAsync(ProductionOrder order, CancellationToken cancellationToken)
    {
        return Task.FromResult(order.Source == OrderSource.Erp && erpChange.IsActive);
    }

    /// <summary>
    /// Runs one action on several orders. Every order is handled and saved on its own: an order that cannot take the
    /// action (wrong status, readiness problem, missing right) is reported, and the others are still processed.
    /// </summary>
    public async Task<BulkOrderResultDto> BulkActionAsync(
        BulkOrderActionRequest request,
        CancellationToken cancellationToken = default)
    {
        const int maximumOrders = 200;
        var orderIds = (request.OrderIds ?? []).Distinct().ToList();
        if (orderIds.Count == 0)
        {
            throw new ValidationFailedException(nameof(request.OrderIds), "Select at least one order.");
        }
        if (orderIds.Count > maximumOrders)
        {
            throw new ValidationFailedException(
                nameof(request.OrderIds),
                $"At most {maximumOrders} orders can be changed at once.");
        }
        if (request.Action == BulkOrderAction.SetPriority && request.Priority is null)
        {
            throw new ValidationFailedException(nameof(request.Priority), "Give the new priority (1 to 9).");
        }
        var numbers = await Db.ProductionOrders
            .AsNoTracking()
            .Where(productionOrder => orderIds.Contains(productionOrder.Id))
            .ToDictionaryAsync(productionOrder => productionOrder.Id, productionOrder => productionOrder.Number, cancellationToken);

        var results = new List<BulkOrderItemResultDto>();
        foreach (var orderId in orderIds)
        {
            var orderNumber = numbers.GetValueOrDefault(orderId);
            try
            {
                var resultingOrder = request.Action switch
                {
                    BulkOrderAction.Release => await ReleaseAsync(
                        orderId,
                        new ReleaseOrderRequest(request.OverrideReason, request.RequireMaterialAvailability),
                        cancellationToken),
                    BulkOrderAction.Hold => await HoldAsync(orderId, request.Reason, cancellationToken, request.ReasonCode),
                    BulkOrderAction.Resume => await ResumeAsync(orderId, cancellationToken),
                    BulkOrderAction.Cancel => await CancelAsync(orderId, request.Reason, cancellationToken, request.ReasonCode),
                    _ => await ChangePriorityAsync(orderId, request.Priority!.Value, cancellationToken),
                };
                results.Add(new BulkOrderItemResultDto(
                    orderId,
                    resultingOrder.Number,
                    true,
                    $"{request.Action} done; order is now {resultingOrder.Status}."));
            }
            catch (Exception exception) when (exception is DomainException or ApplicationErrorException)
            {
                results.Add(new BulkOrderItemResultDto(orderId, orderNumber, false, exception.Message));
            }
        }
        return new BulkOrderResultDto(
            results.Count(result => result.Succeeded),
            results.Count(result => !result.Succeeded),
            results);
    }

    public Task<OrderDto> HoldAsync(
        Guid id,
        string? reason,
        CancellationToken cancellationToken = default,
        string? reasonCode = null)
    {
        return ActWithReasonAsync(
            id,
            Permissions.Production.Supervise,
            ReasonContext.OrderHold,
            reasonCode,
            reason,
            (productionOrder, now, actor, reasonText) => productionOrder.Hold(reasonText ?? "", now, actor),
            reasonText => $"put on hold ({reasonText})",
            cancellationToken);
    }

    public Task<OrderDto> ResumeAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return ActAsync(
            id,
            Permissions.Production.Supervise,
            (productionOrder, now, actor) => productionOrder.Resume(now, actor),
            "resumed",
            cancellationToken);
    }

    public Task<OrderDto> CancelAsync(
        Guid id,
        string? reason,
        CancellationToken cancellationToken = default,
        string? reasonCode = null)
    {
        return ActWithReasonAsync(
            id,
            Permissions.Production.Plan,
            ReasonContext.OrderCancel,
            reasonCode,
            reason,
            (productionOrder, now, actor, reasonText) => productionOrder.Cancel(reasonText ?? "", now, actor),
            reasonText => $"cancelled ({reasonText})",
            cancellationToken);
    }

    public async Task<OrderDto> CompleteAsync(
        Guid id,
        string? shortCloseReason,
        CancellationToken cancellationToken = default,
        string? reasonCode = null)
    {
        // Completing short overrides the normal flow, so it needs supervisor rights; a normal completion only execution rights.
        var isShortClose = !string.IsNullOrWhiteSpace(shortCloseReason) || !string.IsNullOrWhiteSpace(reasonCode);
        var permission = isShortClose
            ? Permissions.Production.Supervise
            : Permissions.Production.Execute;
        return await ActWithReasonAsync(
            id,
            permission,
            ReasonContext.OrderShortClose,
            reasonCode,
            shortCloseReason,
            (productionOrder, now, actor, reasonText) => productionOrder.Complete(now, actor, reasonText),
            reasonText => string.IsNullOrWhiteSpace(reasonText) ? "completed" : $"completed short ({reasonText})",
            cancellationToken);
    }

    public Task<OrderDto> CloseAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return ActAsync(
            id,
            Permissions.Production.Supervise,
            (productionOrder, now, actor) => productionOrder.Close(now, actor),
            "closed",
            cancellationToken);
    }

    public async Task<OrderDto> SplitAsync(Guid id, decimal quantity, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Plan, cancellationToken);
        var order = await data.LoadAsync(id, cancellationToken);
        var child = order.Split(await data.NextNumberAsync(order.Number.StartsWith("BO-") ? "BO"
            : order.Type == OrderType.Rework ? "RW"
            : "PO", cancellationToken), quantity, clock.UtcNow, guard.ActorName);
        Db.ProductionOrders.Add(child);
        return await SaveAsync(
            order,
            $"split: {quantity:0.###} units moved to new order {child.Number}",
            cancellationToken);
    }

    public async Task<OrderDto> MergeAsync(
        Guid targetId,
        MergeRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Plan, cancellationToken);
        if (request.SourceOrderIds is not { Count: > 0 })
        {
            throw new ValidationFailedException(nameof(request.SourceOrderIds), "Select the orders to merge.");
        }
        var target = await data.LoadAsync(targetId, cancellationToken);
        var now = clock.UtcNow;
        var numbers = new List<string>();
        foreach (var sourceId in request.SourceOrderIds.Distinct())
        {
            var source = await data.LoadAsync(sourceId, cancellationToken);
            target.Merge(source, now, guard.ActorName);
            numbers.Add(source.Number);
            audit.Record(
                AuditAction.BusinessEvent,
                nameof(ProductionOrder),
                source.Id.ToString(),
                $"Production order {source.Number} merged into {target.Number}");
        }
        return await SaveAsync(target, $"merged with {string.Join(", ", numbers)}", cancellationToken);
    }

    public async Task<OrderDto> CreateReworkOrderAsync(
        Guid id,
        ReworkOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Supervise, cancellationToken);
        var order = await data.LoadAsync(id, cancellationToken);
        var now = clock.UtcNow;
        Routing routing;
        if (request.RoutingId is { } roleId)
        {
            routing = await data.LoadRoutingAsync(roleId, cancellationToken);
        }
        else
        {
            var candidates = (await data.RoutingsOfProductAsync(
                order.ProductId,
                cancellationToken)).Where(existingRouting => existingRouting.Type == RoutingType.Rework).ToList();
            routing = RoutingSelector.Select(
                candidates,
                new RoutingSelectionCriteria(
                    order.ProductId,
                    now,
                    order.PlantId,
                    order.ProductionLineId,
                    null,
                    order.ProductVariantId,
                    request.Quantity,
                    RoutingType.Rework))?.Routing
                      ?? throw new ValidationFailedException(
                          nameof(request.RoutingId),
                          "The product has no released rework routing for this plant. Create one in Engineering → Routings (type Rework).");
        }
        if (routing.ProductId != order.ProductId)
        {
            throw new ValidationFailedException(
                nameof(request.RoutingId),
                "The rework routing is not a routing of the order's product.");
        }
        var revision = routing.EffectiveRevision(now)
            ?? throw new ValidationFailedException(
                nameof(request.RoutingId),
                $"Routing {routing.Code} has no released revision.");
        var rework = order.CreateReworkOrder(
            await data.NextNumberAsync("RW", cancellationToken),
            request.Quantity,
            routing,
            revision,
            now,
            guard.ActorName,
            request.Priority);
        Db.ProductionOrders.Add(rework);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(ProductionOrder),
            rework.Id.ToString(),
            $"Rework order {rework.Number} created for {request.Quantity:0.###} units of order {order.Number}");
        await outboundEvents.OrderChangedAsync(rework, "rework order created", cancellationToken);
        await Db.SaveChangesAsync(cancellationToken);
        return await mapper.OrderAsync(rework, cancellationToken);
    }

    private async Task<OrderDto> ActAsync(
        Guid id,
        string permission,
        Action<ProductionOrder, DateTimeOffset, string> action,
        string description,
        CancellationToken cancellationToken)
    {
        await guard.DemandAsync(permission, cancellationToken);
        var order = await data.LoadAsync(id, cancellationToken);
        action(order, clock.UtcNow, guard.ActorName);
        return await SaveAsync(order, description, cancellationToken);
    }

    /// <summary>
    /// Like <see cref="ActAsync"/>, for actions that give a reason: the reason code is checked and recorded in the
    /// shared catalog, and the module's own reason text is the typed text or the name of the code.
    /// </summary>
    private async Task<OrderDto> ActWithReasonAsync(
        Guid id,
        string permission,
        ReasonContext context,
        string? reasonCode,
        string? freeText,
        Action<ProductionOrder, DateTimeOffset, string, string?> action,
        Func<string?, string> describe,
        CancellationToken cancellationToken)
    {
        await guard.DemandAsync(permission, cancellationToken);
        var order = await data.LoadAsync(id, cancellationToken);
        var resolution = await reasonCodeRecorder.RecordAsync(
            new ReasonCapture(
                context,
                reasonCode,
                freeText,
                new ReasonEventFacts(PlantId: order.PlantId, ProductionOrderId: order.Id, SourceType: nameof(ProductionOrder), SourceId: order.Id)),
            cancellationToken);
        action(order, clock.UtcNow, guard.ActorName, resolution.Text);
        return await SaveAsync(order, describe(resolution.Text), cancellationToken);
    }

    private async Task<OrderDto> SaveAsync(
        ProductionOrder order,
        string? businessEvent,
        CancellationToken cancellationToken)
    {
        if (businessEvent is not null)
        {
            audit.Record(
                AuditAction.BusinessEvent,
                nameof(ProductionOrder),
                order.Id.ToString(),
                $"Production order {order.Number} {businessEvent}");
        }
        await outboundEvents.OrderChangedAsync(order, businessEvent ?? "planning changed", cancellationToken);
        await Db.SaveChangesAsync(cancellationToken);
        return await mapper.OrderAsync(order, cancellationToken);
    }
}
