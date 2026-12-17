using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Engineering;
using MES.Domain.MasterData;
using Microsoft.EntityFrameworkCore;

namespace MES.Engineering;

/// <summary>Material facts needed by engineering screens and rules.</summary>
internal sealed record MaterialInfo(
    Guid Id,
    string Code,
    string Name,
    MaterialType Type,
    MaterialStatus Status,
    Guid BaseUomId);

/// <summary>Shared loading helpers for the engineering services (aggregate loads, lookups, multi-level structures).</summary>
internal sealed class EngineeringData(IApplicationDbContext dbContext)
{
    public IApplicationDbContext Db => dbContext;

    public IQueryable<Bom> BomsWithItems(bool tracking)
    {
        return (tracking ? dbContext.Boms : dbContext.Boms.AsNoTracking())
            .Include(bom => bom.Revisions)
            .ThenInclude(bomRevision => bomRevision.Items)
            .ThenInclude(bomItem => bomItem.Substitutes)
            .AsSplitQuery();
    }

    public IQueryable<Routing> RoutingsWithOperations(bool tracking)
    {
        return (tracking ? dbContext.Routings : dbContext.Routings.AsNoTracking())
            .Include(routing => routing.Revisions)
            .ThenInclude(routingRevision => routingRevision.Operations)
            .ThenInclude(routingOperation => routingOperation.Tools)
            .Include(routing => routing.Revisions)
            .ThenInclude(routingRevision => routingRevision.Operations)
            .ThenInclude(routingOperation => routingOperation.Checkpoints)
            .Include(routing => routing.Revisions)
            .ThenInclude(routingRevision => routingRevision.Links)
            .AsSplitQuery();
    }

    public async Task<Bom> LoadBomAsync(Guid id, CancellationToken cancellationToken, bool tracking = true)
    {
        return await BomsWithItems(tracking).FirstOrDefaultAsync(bom => bom.Id == id, cancellationToken)
            ?? throw new NotFoundException("BOM", id);
    }

    public async Task<Routing> LoadRoutingAsync(Guid id, CancellationToken cancellationToken, bool tracking = true)
    {
        return await RoutingsWithOperations(tracking).FirstOrDefaultAsync(
            routing => routing.Id == id,
            cancellationToken)
            ?? throw new NotFoundException("Routing", id);
    }

    public async Task<Dictionary<Guid, MaterialInfo>> MaterialsAsync(
        IEnumerable<Guid> ids,
        CancellationToken cancellationToken)
    {
        var list = ids.Distinct().ToList();
        if (list.Count == 0)
        {
            return [];
        }
        return await dbContext.Materials
            .AsNoTracking()
            .Where(material => list.Contains(material.Id))
            .Select(material => new MaterialInfo(
                material.Id,
                material.Code,
                material.Name,
                material.Type,
                material.Status,
                material.BaseUomId))
            .ToDictionaryAsync(materialInfo => materialInfo.Id, cancellationToken);
    }

    public async Task<Dictionary<Guid, string>> UomCodesAsync(CancellationToken cancellationToken)
    {
        return await dbContext.UnitsOfMeasure
            .AsNoTracking()
            .ToDictionaryAsync(
                unitOfMeasure => unitOfMeasure.Id,
                unitOfMeasure => unitOfMeasure.Code,
                cancellationToken);
    }

    public async Task<UomConverter> UomConverterAsync(CancellationToken cancellationToken)
    {
        return new(await dbContext.UomConversions.AsNoTracking().ToListAsync(cancellationToken));
    }

    public async Task<Dictionary<Guid, string>> ChangeOrderNumbersAsync(
        IEnumerable<Guid?> ids,
        CancellationToken cancellationToken)
    {
        var list = ids
            .Where(optionalId => optionalId is not null)
            .Select(optionalId => optionalId!.Value)
            .Distinct()
            .ToList();
        if (list.Count == 0)
        {
            return [];
        }
        return await dbContext.ChangeOrders
            .AsNoTracking()
            .Where(changeOrder => list.Contains(changeOrder.Id))
            .ToDictionaryAsync(changeOrder => changeOrder.Id, changeOrder => changeOrder.Number, cancellationToken);
    }

    /// <summary>
    /// Loads, level by level, the BOMs of every component that is itself a product (via Product.MaterialId), and
    /// returns a resolver for <see cref="BomExplosion"/>. Each level is one round trip.
    /// </summary>
    public async Task<Func<Guid, BomStructure?>> ChildResolverAsync(
        IEnumerable<BomItem> rootItems,
        BomUsage usage,
        Guid? plantId,
        DateTimeOffset at,
        CancellationToken cancellationToken,
        int maxLevels = 30)
    {
        var resolved = new Dictionary<Guid, BomStructure?>();
        var frontier = rootItems.Select(bomItem => bomItem.MaterialId).Distinct().ToList();
        for (var level = 0; level < maxLevels && frontier.Count > 0; level++)
        {
            var products = await dbContext.Products
                .AsNoTracking()
                .Where(product => product.MaterialId != null && frontier.Contains(product.MaterialId.Value))
                .Select(product => new { product.Id, MaterialId = product.MaterialId!.Value })
                .ToListAsync(cancellationToken);
            var productIds = products.Select(product => product.Id).ToList();
            var boms = productIds.Count == 0
                ? []
                : await BomsWithItems(false)
                    .Where(bom => productIds.Contains(bom.ProductId))
                    .ToListAsync(cancellationToken);
            var next = new List<Guid>();
            foreach (var materialId in frontier)
            {
                var productId = products
                    .Where(product => product.MaterialId == materialId)
                    .Select(product => (Guid?)product.Id)
                    .FirstOrDefault();
                var pick = productId is null
                    ? null
                    : BomSelector.Select(boms.Where(bom => bom.ProductId == productId), usage, plantId, null, at);
                resolved[materialId] = pick is { } pickValue
                    ? BomSelector.ToStructure(pickValue.Bom, pickValue.Revision)
                    : null;
                if (pick is { } secondProduct)
                {
                    next.AddRange(secondProduct.Revision.Items.Select(bomItem => bomItem.MaterialId));
                }
            }
            frontier = next.Distinct().Where(materialId => !resolved.ContainsKey(materialId)).ToList();
        }
        return materialId => resolved.GetValueOrDefault(materialId);
    }

    /// <summary>Materials that are the inventory material of a product with at least one BOM.</summary>
    public async Task<HashSet<Guid>> MaterialsWithBomAsync(
        IEnumerable<Guid> materialIds,
        CancellationToken cancellationToken)
    {
        var list = materialIds.Distinct().ToList();
        var result = await (from product in dbContext.Products.AsNoTracking()
                            where product.MaterialId != null && list.Contains(product.MaterialId.Value)
                            where dbContext.Boms.Any(bom => bom.ProductId == product.Id)
                            select product.MaterialId!.Value).ToListAsync(cancellationToken);
        return result.ToHashSet();
    }
}
