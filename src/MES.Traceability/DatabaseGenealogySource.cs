using MES.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace MES.Traceability;

/// <summary>Reads the genealogy from the live database: lots, serial numbers, genealogy links and orders.</summary>
internal sealed class DatabaseGenealogySource(IApplicationDbContext dbContext) : IGenealogySource
{
    private Dictionary<Guid, string>? _uomCodes;

    public async Task<TraceItem?> ItemAsync(TraceNodeKind kind, Guid id, CancellationToken cancellationToken)
    {
        switch (kind)
        {
            case TraceNodeKind.Lot:
                var lots = await LotItemsAsync([id], cancellationToken);
                return lots.FirstOrDefault();
            case TraceNodeKind.Serial:
                var serialItems = await SerialItemsAsync([id], cancellationToken);
                return serialItems.FirstOrDefault();
            case TraceNodeKind.Material:
                var materialItems = await MaterialItemsAsync([id], cancellationToken);
                return materialItems.FirstOrDefault();
            default:
                return null;
        }
    }

    public async Task<TraceOrder?> OrderAsync(Guid orderId, CancellationToken cancellationToken)
    {
        return await (from order in dbContext.ProductionOrders.AsNoTracking()
                      join product in dbContext.Products.AsNoTracking().IgnoreQueryFilters()
                          on order.ProductId equals product.Id
                      where order.Id == orderId
                      select new TraceOrder(order.Id, order.Number, product.Code, order.Status.ToString()))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TraceConsumption>> ConsumedByOrderAsync(
        Guid orderId,
        CancellationToken cancellationToken)
    {
        var links = await dbContext.GenealogyLinks
            .AsNoTracking()
            .Where(link => link.ProductionOrderId == orderId && link.Quantity > 0)
            .ToListAsync(cancellationToken);
        return await ConsumptionsAsync(links, cancellationToken);
    }

    public async Task<IReadOnlyList<TraceConsumption>> ConsumersOfAsync(
        TraceItem item,
        CancellationToken cancellationToken)
    {
        var links = item.Kind == TraceNodeKind.Lot
            ? await dbContext.GenealogyLinks
                .AsNoTracking()
                .Where(link => link.LotId == item.Id && link.Quantity > 0)
                .ToListAsync(cancellationToken)
            : await dbContext.GenealogyLinks
                .AsNoTracking()
                .Where(link => link.SerialUnitId == item.Id && link.Quantity > 0)
                .ToListAsync(cancellationToken);
        var consumptions = new List<TraceConsumption>();
        foreach (var link in links)
        {
            consumptions.Add(new TraceConsumption(link.ProductionOrderId, item, link.Quantity));
        }
        return consumptions;
    }

    public async Task<IReadOnlyList<TraceItem>> OutputsOfOrderAsync(Guid orderId, CancellationToken cancellationToken)
    {
        var lotIds = await dbContext.MaterialLots
            .AsNoTracking()
            .Where(lot => lot.ProductionOrderId == orderId)
            .Select(lot => lot.Id)
            .ToListAsync(cancellationToken);
        var serialIdsWithoutLot = await dbContext.SerialUnits
            .AsNoTracking()
            .Where(serialUnit => serialUnit.ProducedByOrderId == orderId && serialUnit.LotId == null)
            .Select(serialUnit => serialUnit.Id)
            .ToListAsync(cancellationToken);
        var outputs = new List<TraceItem>();
        outputs.AddRange(await LotItemsAsync(lotIds, cancellationToken));
        outputs.AddRange(await SerialItemsAsync(serialIdsWithoutLot, cancellationToken));
        return outputs;
    }

    private async Task<List<TraceConsumption>> ConsumptionsAsync(
        List<Domain.Inventory.GenealogyLink> links,
        CancellationToken cancellationToken)
    {
        var serialIds = links.Where(link => link.SerialUnitId is not null).Select(link => link.SerialUnitId!.Value).Distinct().ToList();
        var lotIds = links
            .Where(link => link.SerialUnitId is null && link.LotId is not null)
            .Select(link => link.LotId!.Value)
            .Distinct()
            .ToList();
        var materialIds = links
            .Where(link => link.SerialUnitId is null && link.LotId is null)
            .Select(link => link.MaterialId)
            .Distinct()
            .ToList();
        var serialItems = (await SerialItemsAsync(serialIds, cancellationToken)).ToDictionary(item => item.Id);
        var lotItems = (await LotItemsAsync(lotIds, cancellationToken)).ToDictionary(item => item.Id);
        var materialItems = (await MaterialItemsAsync(materialIds, cancellationToken)).ToDictionary(item => item.Id);

        // One row per item: the same lot may feed several components of the order.
        var consumptions = new Dictionary<(TraceNodeKind, Guid), TraceConsumption>();
        foreach (var link in links)
        {
            TraceItem? item;
            if (link.SerialUnitId is { } serialUnitId)
            {
                item = serialItems.GetValueOrDefault(serialUnitId);
            }
            else if (link.LotId is { } lotId)
            {
                item = lotItems.GetValueOrDefault(lotId);
            }
            else
            {
                item = materialItems.GetValueOrDefault(link.MaterialId);
            }
            if (item is null)
            {
                continue;
            }
            var key = (item.Kind, item.Id);
            if (consumptions.TryGetValue(key, out var existingConsumption))
            {
                consumptions[key] = existingConsumption with { Quantity = existingConsumption.Quantity + link.Quantity };
            }
            else
            {
                consumptions[key] = new TraceConsumption(link.ProductionOrderId, item, link.Quantity);
            }
        }
        return consumptions.Values
            .OrderBy(consumption => consumption.Item.MaterialCode)
            .ThenBy(consumption => consumption.Item.Number)
            .ToList();
    }

    private async Task<List<TraceItem>> LotItemsAsync(IReadOnlyCollection<Guid> lotIds, CancellationToken cancellationToken)
    {
        if (lotIds.Count == 0)
        {
            return [];
        }
        var uomCodes = await UomCodesAsync(cancellationToken);
        var rows = await (from lot in dbContext.MaterialLots.AsNoTracking()
                          join material in dbContext.Materials.AsNoTracking().IgnoreQueryFilters()
                              on lot.MaterialId equals material.Id
                          where lotIds.Contains(lot.Id)
                          select new
                          {
                              lot.Id,
                              lot.LotNumber,
                              MaterialCode = material.Code,
                              MaterialName = material.Name,
                              lot.Status,
                              lot.ProductionOrderId,
                              material.BaseUomId,
                          })
            .ToListAsync(cancellationToken);
        return rows
            .Select(row => new TraceItem(
                TraceNodeKind.Lot,
                row.Id,
                row.LotNumber,
                row.MaterialCode,
                row.MaterialName,
                row.Status.ToString(),
                row.ProductionOrderId,
                uomCodes.GetValueOrDefault(row.BaseUomId, "?")))
            .ToList();
    }

    private async Task<List<TraceItem>> SerialItemsAsync(
        IReadOnlyCollection<Guid> serialUnitIds,
        CancellationToken cancellationToken)
    {
        if (serialUnitIds.Count == 0)
        {
            return [];
        }
        var uomCodes = await UomCodesAsync(cancellationToken);
        var rows = await (from serialUnit in dbContext.SerialUnits.AsNoTracking()
                          join material in dbContext.Materials.AsNoTracking().IgnoreQueryFilters()
                              on serialUnit.MaterialId equals material.Id
                          where serialUnitIds.Contains(serialUnit.Id)
                          select new
                          {
                              serialUnit.Id,
                              serialUnit.SerialNumber,
                              MaterialCode = material.Code,
                              MaterialName = material.Name,
                              serialUnit.Status,
                              serialUnit.ProducedByOrderId,
                              material.BaseUomId,
                          })
            .ToListAsync(cancellationToken);
        return rows
            .Select(row => new TraceItem(
                TraceNodeKind.Serial,
                row.Id,
                row.SerialNumber,
                row.MaterialCode,
                row.MaterialName,
                row.Status.ToString(),
                row.ProducedByOrderId,
                uomCodes.GetValueOrDefault(row.BaseUomId, "?")))
            .ToList();
    }

    private async Task<List<TraceItem>> MaterialItemsAsync(
        IReadOnlyCollection<Guid> materialIds,
        CancellationToken cancellationToken)
    {
        if (materialIds.Count == 0)
        {
            return [];
        }
        var uomCodes = await UomCodesAsync(cancellationToken);
        var materials = await dbContext.Materials
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(material => materialIds.Contains(material.Id))
            .ToListAsync(cancellationToken);
        return materials
            .Select(material => new TraceItem(
                TraceNodeKind.Material,
                material.Id,
                material.Code,
                material.Code,
                material.Name,
                "Not lot-traced",
                null,
                uomCodes.GetValueOrDefault(material.BaseUomId, "?")))
            .ToList();
    }

    private async Task<Dictionary<Guid, string>> UomCodesAsync(CancellationToken cancellationToken)
    {
        _uomCodes ??= await dbContext.UnitsOfMeasure
            .AsNoTracking()
            .ToDictionaryAsync(unitOfMeasure => unitOfMeasure.Id, unitOfMeasure => unitOfMeasure.Code, cancellationToken);
        return _uomCodes;
    }
}
