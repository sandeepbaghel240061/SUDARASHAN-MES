using MES.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace MES.Production;

/// <summary>Builds DTOs, resolving codes and names in a few batched queries.</summary>
internal sealed class ProductionMapper(ProductionData data)
{
    public async Task<OrderDto> OrderAsync(ProductionOrder o, CancellationToken ct)
    {
        var db = data.Db;
        var product = await db.Products.AsNoTracking().Where(p => p.Id == o.ProductId).Select(p => new { p.Code, p.Name }).FirstAsync(ct);
        var variant = o.ProductVariantId is { } vid
            ? await db.Products.AsNoTracking().SelectMany(p => p.Variants).Where(v => v.Id == vid).Select(v => v.Code).FirstOrDefaultAsync(ct) : null;
        var plant = await db.Plants.AsNoTracking().Where(p => p.Id == o.PlantId).Select(p => p.Code).FirstAsync(ct);
        var line = o.ProductionLineId is { } lid ? await db.ProductionLines.AsNoTracking().Where(l => l.Id == lid).Select(l => l.Code).FirstOrDefaultAsync(ct) : null;
        var routing = await db.Routings.AsNoTracking().Where(r => r.Id == o.RoutingId)
            .Select(r => new { r.Code, Rev = r.Revisions.Where(v => v.Id == o.RoutingRevisionId).Select(v => v.RevisionCode).FirstOrDefault() }).FirstAsync(ct);
        string? bomLabel = null;
        if (o.BomId is { } bid)
        {
            var bom = await db.Boms.AsNoTracking().Where(b => b.Id == bid)
                .Select(b => new { b.Name, b.Usage, Rev = b.Revisions.Where(v => v.Id == o.BomRevisionId).Select(v => v.RevisionCode).FirstOrDefault() }).FirstAsync(ct);
            bomLabel = $"{bom.Name} ({bom.Usage}) rev {bom.Rev}";
        }
        var customer = o.CustomerId is { } cid ? await db.Customers.AsNoTracking().Where(c => c.Id == cid).Select(c => c.Code).FirstOrDefaultAsync(ct) : null;
        var uoms = await data.UomCodesAsync(ct);

        var relatedIds = new[] { o.ParentOrderId, o.MergedIntoOrderId, o.ReworkOfOrderId }.Where(i => i is not null).Select(i => i!.Value).ToList();
        var related = await db.ProductionOrders.AsNoTracking()
            .Where(x => relatedIds.Contains(x.Id) || x.ParentOrderId == o.Id || x.MergedIntoOrderId == o.Id || x.ReworkOfOrderId == o.Id)
            .Select(x => new { x.Id, x.Number, x.Status, x.Quantity, x.ParentOrderId, x.MergedIntoOrderId, x.ReworkOfOrderId }).ToListAsync(ct);
        string? NumberOf(Guid? id) => id is null ? null : related.FirstOrDefault(r => r.Id == id)?.Number;
        var relatedDtos = related.Select(r => new RelatedOrderDto(r.Id, r.Number,
            r.Id == o.ParentOrderId ? "Split from" : r.Id == o.MergedIntoOrderId ? "Merged into" : r.Id == o.ReworkOfOrderId ? "Rework of"
            : r.ParentOrderId == o.Id ? "Split off" : r.MergedIntoOrderId == o.Id ? "Merged in" : "Rework order", r.Status, r.Quantity)).ToList();

        var ops = await OperationsAsync(o, ct);
        var materialIds = o.Components.Select(c => c.MaterialId).Distinct().ToList();
        var materials = await db.Materials.AsNoTracking().Where(m => materialIds.Contains(m.Id)).ToDictionaryAsync(m => m.Id, m => new { m.Code, m.Name }, ct);
        var components = o.Components.OrderBy(c => c.OperationNumber).ThenBy(c => c.ItemNumber).Select(c => new OrderComponentDto(c.Id, c.ItemNumber, c.MaterialId,
            materials.GetValueOrDefault(c.MaterialId)?.Code ?? "?", materials.GetValueOrDefault(c.MaterialId)?.Name ?? "?", c.Category, c.RequiredQuantity,
            c.ConsumedQuantity, c.OpenQuantity, uoms.GetValueOrDefault(c.UomId, "?"), c.OperationNumber, c.IsBackflushed, c.IsCritical)).ToList();
        var confirmations = await ConfirmationsAsync(o.Confirmations, new Dictionary<Guid, (string, string?)> { [o.Id] = (o.Number, product.Code) }, ct);

        return new OrderDto(o.Id, o.Number, o.Type, o.Mode, o.Status, o.StatusReason, o.ProductId, product.Code, product.Name, o.ProductVariantId, variant, o.PlantId, plant,
            o.ProductionLineId, line, o.BomId, o.BomRevisionId, bomLabel, o.RoutingId, o.RoutingRevisionId, $"{routing.Code} rev {routing.Rev}", o.Quantity, o.UomId,
            uoms.GetValueOrDefault(o.UomId, "?"), o.Priority, o.PlannedStart, o.DueDate, o.ScheduledStart, o.ScheduledEnd, o.ActualStart, o.ActualEnd, o.BatchNumber,
            o.CustomerId, customer, o.ExternalReference, o.OverDeliveryTolerancePercent, o.Notes, o.ParentOrderId, NumberOf(o.ParentOrderId), o.MergedIntoOrderId,
            NumberOf(o.MergedIntoOrderId), o.ReworkOfOrderId, NumberOf(o.ReworkOfOrderId), o.GoodQuantity, o.ScrapQuantity, o.ReworkQuantity, o.ReworkOpenQuantity,
            o.OpenQuantity, o.ProgressPercent, ops, components, confirmations.OrderByDescending(c => c.ConfirmedAtUtc).ToList(),
            o.Events.OrderByDescending(e => e.OccurredAtUtc).ThenByDescending(e => e.Id).Select(e => new OrderEventDto(e.Kind, e.OccurredAtUtc, e.Actor, e.Message, e.OperationNumber)).ToList(),
            relatedDtos, o.CreatedAtUtc, o.CreatedBy, o.Version);
    }

    public async Task<List<OrderOperationDto>> OperationsAsync(ProductionOrder o, CancellationToken ct)
    {
        var wcs = await data.WorkCenterCodesAsync(o.Operations.Select(x => x.WorkCenterId), ct);
        var machines = await data.MachineCodesAsync(o.Operations.SelectMany(x => new[] { x.MachineId, x.AssignedMachineId }), ct);
        var operators = await data.OperatorNamesAsync(o.Operations.Select(x => x.AssignedOperatorId), ct);
        return o.Operations.OrderBy(x => x.OperationNumber).Select(x => new OrderOperationDto(x.Id, x.OperationNumber, x.Name, x.Description, x.Type, x.Status,
            x.Predecessors, x.WorkCenterId, Code(wcs, x.WorkCenterId), x.MachineId, Code(machines, x.MachineId), x.AssignedMachineId, Code(machines, x.AssignedMachineId),
            x.AssignedOperatorId, Code(operators, x.AssignedOperatorId), x.DispatchSequence, x.SetupTimeSeconds, x.CycleTimeSeconds, x.BaseQuantity,
            Math.Round(x.DurationSeconds(o.Quantity), 0), x.LaborCount, x.SkillCode, x.IsReportingPoint, x.WorkInstructions, Math.Round(o.InputQuantity(x), 6), x.GoodQuantity,
            x.ScrapQuantity, x.ReworkQuantity, o.WipQuantity(x), x.ScheduledStart, x.ScheduledEnd, x.ActualStart, x.ActualEnd)).ToList();
    }

    public async Task<List<ConfirmationDto>> ConfirmationsAsync(IEnumerable<ProductionConfirmation> source, IReadOnlyDictionary<Guid, (string Number, string? ProductCode)> orders,
        CancellationToken ct, IReadOnlyDictionary<Guid, string>? operationNames = null)
    {
        var list = source.ToList();
        var wcs = await data.WorkCenterCodesAsync(list.Select(c => c.WorkCenterId), ct);
        var machines = await data.MachineCodesAsync(list.Select(c => c.MachineId), ct);
        var operators = await data.OperatorNamesAsync(list.Select(c => c.OperatorId), ct);
        if (operationNames is null)
        {
            var opIds = list.Select(c => c.OperationId).Distinct().ToList();
            operationNames = await data.Db.ProductionOrders.AsNoTracking().SelectMany(o => o.Operations).Where(x => opIds.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, x => x.Name, ct);
        }
        return list.Select(c => new ConfirmationDto(c.Id, c.ProductionOrderId, orders.TryGetValue(c.ProductionOrderId, out var on) ? on.Number : "?", c.OperationNumber,
            operationNames.GetValueOrDefault(c.OperationId), Code(wcs, c.WorkCenterId), c.GoodQuantity, c.ScrapQuantity, c.ReworkQuantity, c.ScrapReason,
            Code(operators, c.OperatorId), Code(machines, c.MachineId), c.LaborMinutes, c.IsFinal, c.Comment, c.ConfirmedBy, c.ConfirmedAtUtc, c.ReversalOfId,
            c.IsReversed, orders.TryGetValue(c.ProductionOrderId, out var op) ? op.ProductCode : null)).ToList();
    }

    /// <summary>Dispatch rows for operations of loaded orders (with operations).</summary>
    public async Task<List<DispatchItemDto>> DispatchItemsAsync(IEnumerable<(ProductionOrder Order, OrderOperation Op)> rows, DateTimeOffset now, CancellationToken ct)
    {
        var list = rows.ToList();
        var products = await data.ProductsAsync(list.Select(r => r.Order.ProductId), ct);
        var wcs = await data.WorkCenterCodesAsync(list.Select(r => r.Op.WorkCenterId), ct);
        var machines = await data.MachineCodesAsync(list.Select(r => r.Op.AssignedMachineId), ct);
        var operators = await data.OperatorNamesAsync(list.Select(r => r.Op.AssignedOperatorId), ct);
        var uoms = await data.UomCodesAsync(ct);
        return list.Select(r =>
        {
            var (o, x) = r;
            var p = products.GetValueOrDefault(o.ProductId);
            var late = (o.DueDate is { } d && d < now) || (x.ScheduledEnd is { } se && se < now && x.Status is not (OperationStatus.Completed or OperationStatus.Skipped));
            return new DispatchItemDto(o.Id, o.Number, o.Status, o.Priority, o.ProductId, p.Code ?? "?", p.Name ?? "?", o.BatchNumber, o.DueDate, x.Id, x.OperationNumber, x.Name,
                x.Status, x.WorkCenterId, Code(wcs, x.WorkCenterId), x.DispatchSequence, x.AssignedMachineId, Code(machines, x.AssignedMachineId), x.AssignedOperatorId,
                Code(operators, x.AssignedOperatorId), o.Quantity, Math.Round(o.InputQuantity(x), 6), x.GoodQuantity, x.ScrapQuantity, x.ReworkQuantity, o.WipQuantity(x),
                uoms.GetValueOrDefault(o.UomId, "?"), x.ScheduledStart, x.ScheduledEnd, x.ActualStart, Math.Round(x.DurationSeconds(Math.Max(0, o.Quantity - x.ProcessedQuantity)), 0),
                x.WorkInstructions, late, o.Mode, o.Status == OrderStatus.OnHold);
        }).ToList();
    }

    private static string? Code(IReadOnlyDictionary<Guid, string> map, Guid? id) => id is { } v && map.TryGetValue(v, out var c) ? c : null;
}
