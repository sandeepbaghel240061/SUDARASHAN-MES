using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Common;
using MES.Domain.Engineering;
using MES.Domain.Production;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Production;

public interface IProductionOrderService
{
    Task<PagedResult<OrderSummaryDto>> ListAsync(PageRequest page, OrderListFilter filter, CancellationToken ct = default);
    Task<OrderDto> GetAsync(Guid id, CancellationToken ct = default);
    Task<OrderSourceDto> PreviewSourceAsync(Guid productId, Guid plantId, Guid? variantId, Guid? lineId, decimal quantity, DateTimeOffset? at, CancellationToken ct = default);
    Task<OrderDto> CreateAsync(CreateOrderRequest request, CancellationToken ct = default);
    Task<OrderDto> UpdatePlanningAsync(Guid id, PlanningRequest request, CancellationToken ct = default);
    Task<OrderDto> ReleaseAsync(Guid id, CancellationToken ct = default);
    Task<OrderDto> HoldAsync(Guid id, string? reason, CancellationToken ct = default);
    Task<OrderDto> ResumeAsync(Guid id, CancellationToken ct = default);
    Task<OrderDto> CancelAsync(Guid id, string? reason, CancellationToken ct = default);
    Task<OrderDto> SplitAsync(Guid id, decimal quantity, CancellationToken ct = default);
    Task<OrderDto> MergeAsync(Guid targetId, MergeRequest request, CancellationToken ct = default);
    Task<OrderDto> CompleteAsync(Guid id, string? shortCloseReason, CancellationToken ct = default);
    Task<OrderDto> CloseAsync(Guid id, CancellationToken ct = default);
    Task<OrderDto> CreateReworkOrderAsync(Guid id, ReworkOrderRequest request, CancellationToken ct = default);
}

/// <summary>
/// Production order management: creation from released routings and BOMs (selected automatically or chosen),
/// planning changes, release, hold and resume, cancellation, split and merge, completion (also short), closing,
/// and rework orders.
/// </summary>
internal sealed class ProductionOrderService(ProductionData data, ProductionMapper mapper, IAccessGuard guard, IAuditTrail audit, IClock clock) : IProductionOrderService
{
    private IApplicationDbContext Db => data.Db;

    public async Task<PagedResult<OrderSummaryDto>> ListAsync(PageRequest page, OrderListFilter f, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Production.Read, ct);
        var q = Db.ProductionOrders.AsNoTracking();
        if (f.Status is { } s) q = q.Where(o => o.Status == s);
        if (f.OpenOnly) q = q.Where(o => o.Status != OrderStatus.Closed && o.Status != OrderStatus.Cancelled && o.Status != OrderStatus.Completed);
        if (f.PlantId is { } plantId) q = q.Where(o => o.PlantId == plantId);
        if (f.ProductId is { } pr) q = q.Where(o => o.ProductId == pr);
        var rows = from o in q
                   join p in Db.Products on o.ProductId equals p.Id
                   join pl in Db.Plants on o.PlantId equals pl.Id
                   join u in Db.UnitsOfMeasure on o.UomId equals u.Id
                   join ln in Db.ProductionLines on o.ProductionLineId equals ln.Id into lns from ln in lns.DefaultIfEmpty()
                   select new { o, ProductCode = p.Code, ProductName = p.Name, PlantCode = pl.Code, UomCode = u.Code, LineCode = ln != null ? ln.Code : null };
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            rows = rows.Where(x => EF.Functions.Like(x.o.Number, pattern, "\\") || EF.Functions.Like(x.ProductCode, pattern, "\\")
                                   || (x.o.BatchNumber != null && EF.Functions.Like(x.o.BatchNumber, pattern, "\\"))
                                   || (x.o.ExternalReference != null && EF.Functions.Like(x.o.ExternalReference.ToUpper(), pattern, "\\")));
        }
        var total = await rows.CountAsync(ct);
        var pageRows = await rows.OrderBy(x => x.o.Status == OrderStatus.Closed || x.o.Status == OrderStatus.Cancelled).ThenBy(x => x.o.Priority)
            .ThenBy(x => x.o.DueDate == null).ThenBy(x => x.o.DueDate).ThenByDescending(x => x.o.Number)
            .Skip(page.Skip).Take(page.SafePageSize).ToListAsync(ct);
        var ids = pageRows.Select(x => x.o.Id).ToList();
        var current = await Db.ProductionOrders.AsNoTracking().Where(o => ids.Contains(o.Id)).SelectMany(o => o.Operations)
            .Where(x => x.Status == OperationStatus.Running || x.Status == OperationStatus.Paused || x.Status == OperationStatus.Ready)
            .Select(x => new { x.ProductionOrderId, x.OperationNumber, x.Name, x.Status }).ToListAsync(ct);
        var now = clock.UtcNow;
        return new PagedResult<OrderSummaryDto>(pageRows.Select(x =>
        {
            var o = x.o;
            var cur = current.Where(c => c.ProductionOrderId == o.Id).OrderBy(c => c.Status == OperationStatus.Running ? 0 : c.Status == OperationStatus.Paused ? 1 : 2)
                .ThenBy(c => c.OperationNumber).FirstOrDefault();
            var open = o.Status is not (OrderStatus.Completed or OrderStatus.Closed or OrderStatus.Cancelled);
            return new OrderSummaryDto(o.Id, o.Number, o.Type, o.Mode, o.Status, o.ProductId, x.ProductCode, x.ProductName, x.PlantCode, x.LineCode, o.Quantity, o.GoodQuantity,
                o.ScrapQuantity, x.UomCode, o.Priority, o.PlannedStart, o.DueDate, o.ScheduledStart, o.ScheduledEnd, o.BatchNumber, o.ProgressPercent,
                open && ((o.DueDate is { } d && d < now) || (o.ScheduledEnd is { } se && o.DueDate is { } dd && se > dd)),
                cur is null ? null : $"{cur.OperationNumber} {cur.Name} ({cur.Status})");
        }).ToList(), total, page.SafePage, page.SafePageSize);
    }

    public async Task<OrderDto> GetAsync(Guid id, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Production.Read, ct);
        return await mapper.OrderAsync(await data.LoadAsync(id, ct, tracking: false), ct);
    }

    public async Task<OrderSourceDto> PreviewSourceAsync(Guid productId, Guid plantId, Guid? variantId, Guid? lineId, decimal quantity, DateTimeOffset? at, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Production.Read, ct);
        var product = await Db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == productId, ct) ?? throw new NotFoundException("Product", productId);
        var uom = await Db.UnitsOfMeasure.AsNoTracking().Where(u => u.Id == product.BaseUomId).Select(u => u.Code).FirstAsync(ct);
        var when = at ?? clock.UtcNow;
        var routings = await data.RoutingsOfProductAsync(productId, ct);
        var boms = await data.BomsOfProductAsync(productId, ct);
        var routing = RoutingSelector.Select(routings.Where(r => r.Type != RoutingType.Rework),
            new RoutingSelectionCriteria(productId, when, plantId, lineId, null, variantId, quantity));
        var bom = SelectBom(boms, plantId, variantId, when);
        var explanation = routing is null
            ? "No released standard or alternate routing applies to this product, plant, line, variant, quantity and date. Release a routing first."
            : $"Routing {routing.Value.Routing.Code} rev {routing.Value.Revision.RevisionCode}" +
              (bom is null ? "; no released BOM: the order will have no components." : $"; BOM {bom.Value.Bom.Name} ({bom.Value.Bom.Usage}) rev {bom.Value.Revision.RevisionCode}.");
        return new OrderSourceDto(routing?.Routing.Id, routing is null ? null : $"{routing.Value.Routing.Code} rev {routing.Value.Revision.RevisionCode}",
            bom?.Bom.Id, bom is null ? null : $"{bom.Value.Bom.Name} ({bom.Value.Bom.Usage}) rev {bom.Value.Revision.RevisionCode}", explanation, product.BaseUomId, uom,
            routings.Where(r => r.Revisions.Any(v => v.IsEffectiveAt(when))).OrderBy(r => r.Code).Select(r => new LookupItem(r.Id, r.Code, $"{r.Name} ({r.Type})")).ToList(),
            boms.Where(b => b.Revisions.Any(v => v.IsEffectiveAt(when))).OrderBy(b => b.Usage).Select(b => new LookupItem(b.Id, b.Usage.ToString(), b.Name)).ToList());
    }

    /// <summary>Manufacturing BOM first, then production, assembly, batch and finally the engineering BOM.</summary>
    private static (Bom Bom, BomRevision Revision)? SelectBom(IReadOnlyCollection<Bom> boms, Guid plantId, Guid? variantId, DateTimeOffset at)
    {
        foreach (var usage in new[] { BomUsage.Manufacturing, BomUsage.Production, BomUsage.Assembly, BomUsage.Batch, BomUsage.Engineering })
            if (BomSelector.Select(boms, usage, plantId, variantId, at) is { } pick) return pick;
        return null;
    }

    public async Task<OrderDto> CreateAsync(CreateOrderRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Production.Plan, ct);
        var product = await Db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == r.ProductId, ct) ?? throw new NotFoundException("Product", r.ProductId);
        if (!product.IsActive) throw new ValidationFailedException(nameof(r.ProductId), $"Product {product.Code} is inactive.");
        if (!await Db.Plants.AnyAsync(p => p.Id == r.PlantId && p.IsActive, ct)) throw new ValidationFailedException(nameof(r.PlantId), "Select an active plant.");
        if (r.ProductionLineId is { } line && await data.PlantOfLineAsync(line, ct) != r.PlantId)
            throw new ValidationFailedException(nameof(r.ProductionLineId), "The production line does not belong to the plant.");
        if (r.ProductVariantId is { } v && !await Db.Products.AsNoTracking().Where(p => p.Id == r.ProductId).SelectMany(p => p.Variants).AnyAsync(x => x.Id == v, ct))
            throw new ValidationFailedException(nameof(r.ProductVariantId), "The variant does not belong to the product.");
        var uomId = r.UomId ?? product.BaseUomId;
        if (uomId != product.BaseUomId)
            throw new ValidationFailedException(nameof(r.UomId), "Orders are planned in the product's base unit of measure.");
        if (r.CustomerId is { } c && !await Db.Customers.AnyAsync(x => x.Id == c, ct)) throw new ValidationFailedException(nameof(r.CustomerId), "Customer not found.");

        var now = clock.UtcNow;
        var at = r.PlannedStart ?? now;
        Routing routing;
        RoutingRevision routingRevision;
        if (r.RoutingId is { } rid)
        {
            routing = await data.LoadRoutingAsync(rid, ct);
            routingRevision = routing.EffectiveRevision(at) ?? throw new ValidationFailedException(nameof(r.RoutingId), $"Routing {routing.Code} has no released revision effective on {at:yyyy-MM-dd}.");
        }
        else
        {
            var pick = RoutingSelector.Select((await data.RoutingsOfProductAsync(r.ProductId, ct)).Where(x => x.Type != RoutingType.Rework),
                           new RoutingSelectionCriteria(r.ProductId, at, r.PlantId, r.ProductionLineId, null, r.ProductVariantId, r.Quantity))
                       ?? throw new ValidationFailedException(nameof(r.RoutingId), $"No released routing applies to product {product.Code} in this plant on {at:yyyy-MM-dd}.");
            (routing, routingRevision) = pick;
        }
        Bom? bom = null;
        BomRevision? bomRevision = null;
        var boms = await data.BomsOfProductAsync(r.ProductId, ct);
        if (r.BomId is { } bid)
        {
            bom = boms.FirstOrDefault(b => b.Id == bid) ?? throw new ValidationFailedException(nameof(r.BomId), "The BOM is not an active BOM of the product.");
            bomRevision = bom.EffectiveRevision(at) ?? throw new ValidationFailedException(nameof(r.BomId), $"The BOM has no released revision effective on {at:yyyy-MM-dd}.");
        }
        else if (SelectBom(boms, r.PlantId, r.ProductVariantId, at) is { } bp) (bom, bomRevision) = bp;

        var number = await data.NextNumberAsync(r.Mode is ManufacturingMode.Batch or ManufacturingMode.Process ? "BO" : "PO", ct);
        var header = new ProductionOrderHeader(OrderType.Standard, r.Mode, r.ProductId, r.ProductVariantId, r.PlantId, r.ProductionLineId, r.Quantity, uomId, r.Priority,
            r.PlannedStart, r.DueDate, r.BatchNumber, r.CustomerId, r.ExternalReference, r.OverDeliveryTolerancePercent, r.Notes);
        var order = ProductionOrder.Create(number, header, routing, routingRevision, bom, bomRevision, now, guard.ActorName);
        if (r.Release) order.Release(now, guard.ActorName);
        Db.ProductionOrders.Add(order);
        audit.Record(AuditAction.BusinessEvent, nameof(ProductionOrder), order.Id.ToString(), $"Production order {order.Number} created for {product.Code}, {order.Quantity:0.###} units" + (r.Release ? " and released" : ""));
        await Db.SaveChangesAsync(ct);
        return await mapper.OrderAsync(order, ct);
    }

    public async Task<OrderDto> UpdatePlanningAsync(Guid id, PlanningRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Production.Plan, ct);
        var order = await data.LoadAsync(id, ct);
        if (r.Version is { } v) Db.ExpectVersion(order, v);
        if (r.ProductionLineId is { } line && await data.PlantOfLineAsync(line, ct) != order.PlantId)
            throw new ValidationFailedException(nameof(r.ProductionLineId), "The production line does not belong to the order's plant.");
        order.UpdatePlanning(new ProductionOrderPlanning(r.Priority, r.PlannedStart, r.DueDate, r.ProductionLineId, r.BatchNumber, r.OverDeliveryTolerancePercent, r.Notes),
            clock.UtcNow, guard.ActorName);
        return await SaveAsync(order, null, ct);
    }

    public Task<OrderDto> ReleaseAsync(Guid id, CancellationToken ct = default)
        => ActAsync(id, Permissions.Production.Plan, (o, now, actor) => o.Release(now, actor), "released", ct);

    public Task<OrderDto> HoldAsync(Guid id, string? reason, CancellationToken ct = default)
        => ActAsync(id, Permissions.Production.Supervise, (o, now, actor) => o.Hold(reason ?? "", now, actor), $"put on hold ({reason})", ct);

    public Task<OrderDto> ResumeAsync(Guid id, CancellationToken ct = default)
        => ActAsync(id, Permissions.Production.Supervise, (o, now, actor) => o.Resume(now, actor), "resumed", ct);

    public Task<OrderDto> CancelAsync(Guid id, string? reason, CancellationToken ct = default)
        => ActAsync(id, Permissions.Production.Plan, (o, now, actor) => o.Cancel(reason ?? "", now, actor), $"cancelled ({reason})", ct);

    public async Task<OrderDto> CompleteAsync(Guid id, string? shortCloseReason, CancellationToken ct = default)
    {
        // Completing short overrides the normal flow, so it needs supervisor rights; a normal completion only execution rights.
        var permission = string.IsNullOrWhiteSpace(shortCloseReason) ? Permissions.Production.Execute : Permissions.Production.Supervise;
        return await ActAsync(id, permission, (o, now, actor) => o.Complete(now, actor, shortCloseReason),
            string.IsNullOrWhiteSpace(shortCloseReason) ? "completed" : $"completed short ({shortCloseReason})", ct);
    }

    public Task<OrderDto> CloseAsync(Guid id, CancellationToken ct = default)
        => ActAsync(id, Permissions.Production.Supervise, (o, now, actor) => o.Close(now, actor), "closed", ct);

    public async Task<OrderDto> SplitAsync(Guid id, decimal quantity, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Production.Plan, ct);
        var order = await data.LoadAsync(id, ct);
        var child = order.Split(await data.NextNumberAsync(order.Number.StartsWith("BO-") ? "BO" : order.Type == OrderType.Rework ? "RW" : "PO", ct), quantity, clock.UtcNow, guard.ActorName);
        Db.ProductionOrders.Add(child);
        return await SaveAsync(order, $"split: {quantity:0.###} units moved to new order {child.Number}", ct);
    }

    public async Task<OrderDto> MergeAsync(Guid targetId, MergeRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Production.Plan, ct);
        if (r.SourceOrderIds is not { Count: > 0 }) throw new ValidationFailedException(nameof(r.SourceOrderIds), "Select the orders to merge.");
        var target = await data.LoadAsync(targetId, ct);
        var now = clock.UtcNow;
        var numbers = new List<string>();
        foreach (var sourceId in r.SourceOrderIds.Distinct())
        {
            var source = await data.LoadAsync(sourceId, ct);
            target.Merge(source, now, guard.ActorName);
            numbers.Add(source.Number);
            audit.Record(AuditAction.BusinessEvent, nameof(ProductionOrder), source.Id.ToString(), $"Production order {source.Number} merged into {target.Number}");
        }
        return await SaveAsync(target, $"merged with {string.Join(", ", numbers)}", ct);
    }

    public async Task<OrderDto> CreateReworkOrderAsync(Guid id, ReworkOrderRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Production.Supervise, ct);
        var order = await data.LoadAsync(id, ct);
        var now = clock.UtcNow;
        Routing routing;
        if (r.RoutingId is { } rid) routing = await data.LoadRoutingAsync(rid, ct);
        else
        {
            var candidates = (await data.RoutingsOfProductAsync(order.ProductId, ct)).Where(x => x.Type == RoutingType.Rework).ToList();
            routing = RoutingSelector.Select(candidates, new RoutingSelectionCriteria(order.ProductId, now, order.PlantId, order.ProductionLineId, null, order.ProductVariantId, r.Quantity, RoutingType.Rework))?.Routing
                      ?? throw new ValidationFailedException(nameof(r.RoutingId), "The product has no released rework routing for this plant. Create one in Engineering → Routings (type Rework).");
        }
        if (routing.ProductId != order.ProductId) throw new ValidationFailedException(nameof(r.RoutingId), "The rework routing is not a routing of the order's product.");
        var revision = routing.EffectiveRevision(now) ?? throw new ValidationFailedException(nameof(r.RoutingId), $"Routing {routing.Code} has no released revision.");
        var rework = order.CreateReworkOrder(await data.NextNumberAsync("RW", ct), r.Quantity, routing, revision, now, guard.ActorName, r.Priority);
        Db.ProductionOrders.Add(rework);
        audit.Record(AuditAction.BusinessEvent, nameof(ProductionOrder), rework.Id.ToString(), $"Rework order {rework.Number} created for {r.Quantity:0.###} units of order {order.Number}");
        await Db.SaveChangesAsync(ct);
        return await mapper.OrderAsync(rework, ct);
    }

    private async Task<OrderDto> ActAsync(Guid id, string permission, Action<ProductionOrder, DateTimeOffset, string> action, string description, CancellationToken ct)
    {
        await guard.DemandAsync(permission, ct);
        var order = await data.LoadAsync(id, ct);
        action(order, clock.UtcNow, guard.ActorName);
        return await SaveAsync(order, description, ct);
    }

    private async Task<OrderDto> SaveAsync(ProductionOrder order, string? businessEvent, CancellationToken ct)
    {
        if (businessEvent is not null) audit.Record(AuditAction.BusinessEvent, nameof(ProductionOrder), order.Id.ToString(), $"Production order {order.Number} {businessEvent}");
        await Db.SaveChangesAsync(ct);
        return await mapper.OrderAsync(order, ct);
    }
}
