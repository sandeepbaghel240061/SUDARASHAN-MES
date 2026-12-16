using MES.Application.Abstractions;
using MES.Domain.Production;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Production;

public interface IProductionMonitoringService
{
    Task<ProductionOverviewDto> OverviewAsync(Guid? plantId, CancellationToken ct = default);
    /// <summary>Work in process per work center: queued and running operations of released orders.</summary>
    Task<IReadOnlyList<WipDto>> WipAsync(Guid? plantId, CancellationToken ct = default);
    /// <summary>Production history: confirmations (including reversals) filtered by time, work center, order or product.</summary>
    Task<PagedResult<ConfirmationDto>> HistoryAsync(PageRequest page, HistoryFilter filter, CancellationToken ct = default);
}

internal sealed class ProductionMonitoringService(ProductionData data, ProductionMapper mapper, IAccessGuard guard, IClock clock) : IProductionMonitoringService
{
    private IApplicationDbContext Db => data.Db;

    public async Task<ProductionOverviewDto> OverviewAsync(Guid? plantId, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Production.Read, ct);
        var now = clock.UtcNow;
        var dayStart = new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero);
        var q = Db.ProductionOrders.AsNoTracking().Where(o => plantId == null || o.PlantId == plantId);
        var counts = await q.GroupBy(o => o.Status).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);
        var completedToday = await q.CountAsync(o => o.ActualEnd >= dayStart && (o.Status == OrderStatus.Completed || o.Status == OrderStatus.Closed), ct);
        var late = await q.CountAsync(o => o.DueDate < now && (o.Status == OrderStatus.Created || o.Status == OrderStatus.Released || o.Status == OrderStatus.InProgress || o.Status == OrderStatus.OnHold), ct);
        var today = await q.SelectMany(o => o.Confirmations).Where(c => c.ConfirmedAtUtc >= dayStart)
            .GroupBy(_ => 1).Select(g => new { Good = g.Sum(c => c.GoodQuantity), Scrap = g.Sum(c => c.ScrapQuantity), Rework = g.Sum(c => c.ReworkQuantity) })
            .FirstOrDefaultAsync(ct);
        return new ProductionOverviewDto(counts.GetValueOrDefault(OrderStatus.Created), counts.GetValueOrDefault(OrderStatus.Released), counts.GetValueOrDefault(OrderStatus.InProgress),
            counts.GetValueOrDefault(OrderStatus.OnHold), completedToday, late, today?.Good ?? 0, today?.Scrap ?? 0, today?.Rework ?? 0);
    }

    public async Task<IReadOnlyList<WipDto>> WipAsync(Guid? plantId, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Production.Read, ct);
        var active = new[] { OperationStatus.Ready, OperationStatus.Running, OperationStatus.Paused };
        var orders = await data.OrdersWithOperations()
            .Where(o => (plantId == null || o.PlantId == plantId) && (o.Status == OrderStatus.Released || o.Status == OrderStatus.InProgress || o.Status == OrderStatus.OnHold))
            .ToListAsync(ct);
        var rows = orders.SelectMany(o => o.Operations.Where(x => x.WorkCenterId != null && active.Contains(x.Status)).Select(x => (o, x))).ToList();
        var items = await mapper.DispatchItemsAsync(rows, clock.UtcNow, ct);
        var wcIds = items.Select(i => i.WorkCenterId!.Value).Distinct().ToList();
        var wcs = await Db.WorkCenters.AsNoTracking().Where(w => wcIds.Contains(w.Id)).ToDictionaryAsync(w => w.Id, w => new { w.Code, w.Name }, ct);
        return items.GroupBy(i => i.WorkCenterId!.Value).Select(g => new WipDto(g.Key, wcs[g.Key].Code, wcs[g.Key].Name,
                g.Count(i => i.Status == OperationStatus.Ready), g.Count(i => i.Status is OperationStatus.Running or OperationStatus.Paused),
                g.Sum(i => i.WipQuantity), ShopFloorService.Order(g).ToList()))
            .OrderBy(w => w.WorkCenterCode).ToList();
    }

    public async Task<PagedResult<ConfirmationDto>> HistoryAsync(PageRequest page, HistoryFilter f, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Production.Read, ct);
        var q = from o in Db.ProductionOrders.AsNoTracking()
                from c in o.Confirmations
                join p in Db.Products on o.ProductId equals p.Id
                select new { c, o.Number, ProductCode = p.Code, o.ProductId };
        if (f.From is { } from) q = q.Where(x => x.c.ConfirmedAtUtc >= from);
        if (f.To is { } to) q = q.Where(x => x.c.ConfirmedAtUtc < to);
        if (f.WorkCenterId is { } wc) q = q.Where(x => x.c.WorkCenterId == wc);
        if (f.OrderId is { } oid) q = q.Where(x => x.c.ProductionOrderId == oid);
        if (f.ProductId is { } pid) q = q.Where(x => x.ProductId == pid);
        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(x => x.c.ConfirmedAtUtc).Skip(page.Skip).Take(page.SafePageSize).ToListAsync(ct);
        var orders = rows.GroupBy(x => x.c.ProductionOrderId).ToDictionary(g => g.Key, g => (g.First().Number, (string?)g.First().ProductCode));
        var items = await mapper.ConfirmationsAsync(rows.Select(x => x.c), orders, ct);
        return new PagedResult<ConfirmationDto>(items, total, page.SafePage, page.SafePageSize);
    }
}
