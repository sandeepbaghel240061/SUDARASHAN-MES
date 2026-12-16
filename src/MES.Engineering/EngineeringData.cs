using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Engineering;
using MES.Domain.MasterData;
using Microsoft.EntityFrameworkCore;

namespace MES.Engineering;

/// <summary>Material facts needed by engineering screens and rules.</summary>
internal sealed record MaterialInfo(Guid Id, string Code, string Name, MaterialType Type, MaterialStatus Status, Guid BaseUomId);

/// <summary>Shared loading helpers for the engineering services (aggregate loads, lookups, multi-level structures).</summary>
internal sealed class EngineeringData(IApplicationDbContext db)
{
    public IApplicationDbContext Db => db;

    public IQueryable<Bom> BomsWithItems(bool tracking) =>
        (tracking ? db.Boms : db.Boms.AsNoTracking())
        .Include(b => b.Revisions).ThenInclude(r => r.Items).ThenInclude(i => i.Substitutes)
        .AsSplitQuery();

    public IQueryable<Routing> RoutingsWithOperations(bool tracking) =>
        (tracking ? db.Routings : db.Routings.AsNoTracking())
        .Include(r => r.Revisions).ThenInclude(v => v.Operations).ThenInclude(o => o.Tools)
        .Include(r => r.Revisions).ThenInclude(v => v.Operations).ThenInclude(o => o.Checkpoints)
        .Include(r => r.Revisions).ThenInclude(v => v.Links)
        .AsSplitQuery();

    public async Task<Bom> LoadBomAsync(Guid id, CancellationToken ct, bool tracking = true)
        => await BomsWithItems(tracking).FirstOrDefaultAsync(b => b.Id == id, ct) ?? throw new NotFoundException("BOM", id);

    public async Task<Routing> LoadRoutingAsync(Guid id, CancellationToken ct, bool tracking = true)
        => await RoutingsWithOperations(tracking).FirstOrDefaultAsync(r => r.Id == id, ct) ?? throw new NotFoundException("Routing", id);

    public async Task<Dictionary<Guid, MaterialInfo>> MaterialsAsync(IEnumerable<Guid> ids, CancellationToken ct)
    {
        var list = ids.Distinct().ToList();
        if (list.Count == 0) return [];
        return await db.Materials.AsNoTracking().Where(m => list.Contains(m.Id))
            .Select(m => new MaterialInfo(m.Id, m.Code, m.Name, m.Type, m.Status, m.BaseUomId))
            .ToDictionaryAsync(m => m.Id, ct);
    }

    public async Task<Dictionary<Guid, string>> UomCodesAsync(CancellationToken ct)
        => await db.UnitsOfMeasure.AsNoTracking().ToDictionaryAsync(u => u.Id, u => u.Code, ct);

    public async Task<UomConverter> UomConverterAsync(CancellationToken ct)
        => new(await db.UomConversions.AsNoTracking().ToListAsync(ct));

    public async Task<Dictionary<Guid, string>> ChangeOrderNumbersAsync(IEnumerable<Guid?> ids, CancellationToken ct)
    {
        var list = ids.Where(i => i is not null).Select(i => i!.Value).Distinct().ToList();
        if (list.Count == 0) return [];
        return await db.ChangeOrders.AsNoTracking().Where(c => list.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Number, ct);
    }

    /// <summary>
    /// Loads, level by level, the BOMs of every component that is itself a product (via Product.MaterialId), and
    /// returns a resolver for <see cref="BomExplosion"/>. Each level is one round trip.
    /// </summary>
    public async Task<Func<Guid, BomStructure?>> ChildResolverAsync(IEnumerable<BomItem> rootItems, BomUsage usage, Guid? plantId, DateTimeOffset at, CancellationToken ct, int maxLevels = 30)
    {
        var resolved = new Dictionary<Guid, BomStructure?>();
        var frontier = rootItems.Select(i => i.MaterialId).Distinct().ToList();
        for (var level = 0; level < maxLevels && frontier.Count > 0; level++)
        {
            var products = await db.Products.AsNoTracking().Where(p => p.MaterialId != null && frontier.Contains(p.MaterialId.Value))
                .Select(p => new { p.Id, MaterialId = p.MaterialId!.Value }).ToListAsync(ct);
            var productIds = products.Select(p => p.Id).ToList();
            var boms = productIds.Count == 0 ? [] : await BomsWithItems(false).Where(b => productIds.Contains(b.ProductId)).ToListAsync(ct);
            var next = new List<Guid>();
            foreach (var materialId in frontier)
            {
                var productId = products.Where(p => p.MaterialId == materialId).Select(p => (Guid?)p.Id).FirstOrDefault();
                var pick = productId is null ? null : BomSelector.Select(boms.Where(b => b.ProductId == productId), usage, plantId, null, at);
                resolved[materialId] = pick is { } x ? BomSelector.ToStructure(x.Bom, x.Revision) : null;
                if (pick is { } p2) next.AddRange(p2.Revision.Items.Select(i => i.MaterialId));
            }
            frontier = next.Distinct().Where(m => !resolved.ContainsKey(m)).ToList();
        }
        return materialId => resolved.GetValueOrDefault(materialId);
    }

    /// <summary>Materials that are the inventory material of a product with at least one BOM.</summary>
    public async Task<HashSet<Guid>> MaterialsWithBomAsync(IEnumerable<Guid> materialIds, CancellationToken ct)
    {
        var list = materialIds.Distinct().ToList();
        var result = await (from p in db.Products.AsNoTracking()
                            where p.MaterialId != null && list.Contains(p.MaterialId.Value)
                            where db.Boms.Any(b => b.ProductId == p.Id)
                            select p.MaterialId!.Value).ToListAsync(ct);
        return result.ToHashSet();
    }
}
