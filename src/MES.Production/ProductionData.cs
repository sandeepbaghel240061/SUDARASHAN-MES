using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Engineering;
using MES.Domain.Production;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Production;

/// <summary>Shared loading and lookup helpers for the production services.</summary>
internal sealed class ProductionData(IApplicationDbContext db, IClock clock)
{
    public IApplicationDbContext Db => db;

    public IQueryable<ProductionOrder> OrdersWithDetails(bool tracking) =>
        (tracking ? db.ProductionOrders : db.ProductionOrders.AsNoTracking())
        .Include(o => o.Operations).Include(o => o.Components).Include(o => o.Confirmations).Include(o => o.Events)
        .AsSplitQuery();

    /// <summary>Orders with operations only (dispatch lists, scheduling, WIP).</summary>
    public IQueryable<ProductionOrder> OrdersWithOperations() =>
        db.ProductionOrders.AsNoTracking().Include(o => o.Operations).AsSplitQuery();

    public async Task<ProductionOrder> LoadAsync(Guid id, CancellationToken ct, bool tracking = true)
        => await OrdersWithDetails(tracking).FirstOrDefaultAsync(o => o.Id == id, ct) ?? throw new NotFoundException("Production order", id);

    public async Task<Guid> OrderIdOfOperationAsync(Guid operationId, CancellationToken ct)
        => await db.ProductionOrders.AsNoTracking().SelectMany(o => o.Operations).Where(o => o.Id == operationId).Select(o => (Guid?)o.ProductionOrderId).FirstOrDefaultAsync(ct)
           ?? throw new NotFoundException("Operation", operationId);

    public async Task<Routing> LoadRoutingAsync(Guid id, CancellationToken ct)
        => await db.Routings.AsNoTracking()
               .Include(r => r.Revisions).ThenInclude(v => v.Operations)
               .Include(r => r.Revisions).ThenInclude(v => v.Links)
               .AsSplitQuery().FirstOrDefaultAsync(r => r.Id == id, ct) ?? throw new NotFoundException("Routing", id);

    public async Task<List<Routing>> RoutingsOfProductAsync(Guid productId, CancellationToken ct)
        => await db.Routings.AsNoTracking().Where(r => r.ProductId == productId && r.IsActive)
            .Include(r => r.Revisions).ThenInclude(v => v.Operations)
            .Include(r => r.Revisions).ThenInclude(v => v.Links)
            .AsSplitQuery().ToListAsync(ct);

    public async Task<List<Bom>> BomsOfProductAsync(Guid productId, CancellationToken ct)
        => await db.Boms.AsNoTracking().Where(b => b.ProductId == productId && b.IsActive)
            .Include(b => b.Revisions).ThenInclude(r => r.Items)
            .AsSplitQuery().ToListAsync(ct);

    /// <summary>Next number in the form PREFIX-yyyy-0001 (unique index on the number protects against races).</summary>
    public async Task<string> NextNumberAsync(string prefix, CancellationToken ct)
    {
        var stem = $"{prefix}-{clock.UtcNow:yyyy}-";
        var numbers = await db.ProductionOrders.IgnoreQueryFilters().Where(o => o.Number.StartsWith(stem)).Select(o => o.Number).ToListAsync(ct);
        var max = numbers.Select(n => int.TryParse(n[stem.Length..], out var v) ? v : 0).DefaultIfEmpty(0).Max();
        return $"{stem}{max + 1:0000}";
    }

    /// <summary>Several numbers at once (for splits that create orders in one save).</summary>
    public async Task<Func<string>> NumberSourceAsync(string prefix, CancellationToken ct)
    {
        var first = await NextNumberAsync(prefix, ct);
        var stem = first[..first.LastIndexOf('-')];
        var next = int.Parse(first[(first.LastIndexOf('-') + 1)..]);
        return () => $"{stem}-{next++:0000}";
    }

    public async Task<Guid?> PlantOfWorkCenterAsync(Guid workCenterId, CancellationToken ct)
        => await (from wc in db.WorkCenters
                  join l in db.ProductionLines on wc.ProductionLineId equals l.Id
                  join a in db.ProductionAreas on l.ProductionAreaId equals a.Id
                  join f in db.Factories on a.FactoryId equals f.Id
                  where wc.Id == workCenterId
                  select (Guid?)f.PlantId).FirstOrDefaultAsync(ct);

    public async Task<Guid?> PlantOfLineAsync(Guid lineId, CancellationToken ct)
        => await (from l in db.ProductionLines
                  join a in db.ProductionAreas on l.ProductionAreaId equals a.Id
                  join f in db.Factories on a.FactoryId equals f.Id
                  where l.Id == lineId
                  select (Guid?)f.PlantId).FirstOrDefaultAsync(ct);

    /// <summary>Work centers of a plant with their line code.</summary>
    public async Task<List<(Guid Id, string Code, string Name, string LineCode, Guid PlantId)>> WorkCentersAsync(Guid? plantId, CancellationToken ct)
    {
        var rows = await (from wc in db.WorkCenters.AsNoTracking()
                          join l in db.ProductionLines on wc.ProductionLineId equals l.Id
                          join a in db.ProductionAreas on l.ProductionAreaId equals a.Id
                          join f in db.Factories on a.FactoryId equals f.Id
                          where wc.IsActive && (plantId == null || f.PlantId == plantId)
                          orderby wc.Code
                          select new { wc.Id, wc.Code, wc.Name, LineCode = l.Code, f.PlantId }).ToListAsync(ct);
        return rows.Select(r => (r.Id, r.Code, r.Name, r.LineCode, r.PlantId)).ToList();
    }

    /// <summary>
    /// Parallel capacity units of each work center: the sum of the units of its active manufacturing resources,
    /// or its number of active machines, or 1.
    /// </summary>
    public async Task<Dictionary<Guid, int>> CapacityUnitsAsync(IEnumerable<Guid> workCenterIds, CancellationToken ct)
    {
        var ids = workCenterIds.Distinct().ToList();
        var resources = await db.Resources.AsNoTracking().Where(r => r.IsActive && r.WorkCenterId != null && ids.Contains(r.WorkCenterId.Value))
            .GroupBy(r => r.WorkCenterId!.Value).Select(g => new { g.Key, Units = g.Sum(r => r.Units) }).ToDictionaryAsync(x => x.Key, x => x.Units, ct);
        var machines = await db.Machines.AsNoTracking().Where(m => m.IsActive && ids.Contains(m.WorkCenterId))
            .GroupBy(m => m.WorkCenterId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);
        return ids.ToDictionary(id => id, id => resources.TryGetValue(id, out var u) && u > 0 ? u : machines.TryGetValue(id, out var m) && m > 0 ? m : 1);
    }

    public async Task<Dictionary<Guid, string>> CodesAsync<T>(IQueryable<T> set, IEnumerable<Guid?> ids, Func<IQueryable<T>, List<Guid>, Task<Dictionary<Guid, string>>> query)
    {
        var list = ids.Where(i => i is not null).Select(i => i!.Value).Distinct().ToList();
        return list.Count == 0 ? [] : await query(set, list);
    }

    public async Task<Dictionary<Guid, string>> WorkCenterCodesAsync(IEnumerable<Guid?> ids, CancellationToken ct)
        => await CodesAsync(db.WorkCenters.AsNoTracking(), ids, (q, l) => q.Where(x => l.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Code, ct));

    public async Task<Dictionary<Guid, string>> MachineCodesAsync(IEnumerable<Guid?> ids, CancellationToken ct)
        => await CodesAsync(db.Machines.AsNoTracking(), ids, (q, l) => q.Where(x => l.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Code, ct));

    public async Task<Dictionary<Guid, string>> OperatorNamesAsync(IEnumerable<Guid?> ids, CancellationToken ct)
        => await CodesAsync(db.Operators.AsNoTracking(), ids, (q, l) => q.Where(x => l.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.FirstName + " " + x.LastName, ct));

    public async Task<Dictionary<Guid, string>> UomCodesAsync(CancellationToken ct)
        => await db.UnitsOfMeasure.AsNoTracking().ToDictionaryAsync(u => u.Id, u => u.Code, ct);

    public async Task<Dictionary<Guid, (string Code, string Name)>> ProductsAsync(IEnumerable<Guid> ids, CancellationToken ct)
    {
        var list = ids.Distinct().ToList();
        return await db.Products.AsNoTracking().Where(p => list.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => (p.Code, p.Name), ct);
    }
}
