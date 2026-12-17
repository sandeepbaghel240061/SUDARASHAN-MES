using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Engineering;
using MES.Domain.Production;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Production;

/// <summary>Shared loading and lookup helpers for the production services.</summary>
internal sealed class ProductionData(IApplicationDbContext dbContext, IClock clock)
{
    public IApplicationDbContext Db => dbContext;

    public IQueryable<ProductionOrder> OrdersWithDetails(bool tracking)
    {
        return (tracking ? dbContext.ProductionOrders : dbContext.ProductionOrders.AsNoTracking())
            .Include(productionOrder => productionOrder.Operations)
            .Include(productionOrder => productionOrder.Components)
            .Include(productionOrder => productionOrder.Confirmations)
            .Include(productionOrder => productionOrder.Events)
            .AsSplitQuery();
    }

    /// <summary>Orders with operations only (dispatch lists, scheduling, WIP).</summary>
    public IQueryable<ProductionOrder> OrdersWithOperations()
    {
        return dbContext.ProductionOrders
            .AsNoTracking()
            .Include(productionOrder => productionOrder.Operations)
            .AsSplitQuery();
    }

    public async Task<ProductionOrder> LoadAsync(Guid id, CancellationToken cancellationToken, bool tracking = true)
    {
        return await OrdersWithDetails(tracking).FirstOrDefaultAsync(
            productionOrder => productionOrder.Id == id,
            cancellationToken)
            ?? throw new NotFoundException("Production order", id);
    }

    public async Task<Guid> OrderIdOfOperationAsync(Guid operationId, CancellationToken cancellationToken)
    {
        return await dbContext.ProductionOrders
            .AsNoTracking()
            .SelectMany(productionOrder => productionOrder.Operations)
            .Where(orderOperation => orderOperation.Id == operationId)
            .Select(orderOperation => (Guid?)orderOperation.ProductionOrderId)
            .FirstOrDefaultAsync(cancellationToken)
               ?? throw new NotFoundException("Operation", operationId);
    }

    public async Task<Routing> LoadRoutingAsync(Guid id, CancellationToken cancellationToken)
    {
        return await dbContext.Routings
            .AsNoTracking()
            .Include(routing => routing.Revisions)
            .ThenInclude(routingRevision => routingRevision.Operations)
            .Include(routing => routing.Revisions)
            .ThenInclude(routingRevision => routingRevision.Links)
            .AsSplitQuery()
            .FirstOrDefaultAsync(routing => routing.Id == id, cancellationToken)
            ?? throw new NotFoundException("Routing", id);
    }

    public async Task<List<Routing>> RoutingsOfProductAsync(Guid productId, CancellationToken cancellationToken)
    {
        return await dbContext.Routings
            .AsNoTracking()
            .Where(routing => routing.ProductId == productId && routing.IsActive)
            .Include(routing => routing.Revisions)
            .ThenInclude(routingRevision => routingRevision.Operations)
            .Include(routing => routing.Revisions)
            .ThenInclude(routingRevision => routingRevision.Links)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Bom>> BomsOfProductAsync(Guid productId, CancellationToken cancellationToken)
    {
        return await dbContext.Boms
            .AsNoTracking()
            .Where(bom => bom.ProductId == productId && bom.IsActive)
            .Include(bom => bom.Revisions)
            .ThenInclude(bomRevision => bomRevision.Items)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
    }

    /// <summary>Next number in the form PREFIX-yyyy-0001 (unique index on the number protects against races).</summary>
    public async Task<string> NextNumberAsync(string prefix, CancellationToken cancellationToken)
    {
        var stem = $"{prefix}-{clock.UtcNow:yyyy}-";
        var numbers = await dbContext.ProductionOrders
            .IgnoreQueryFilters()
            .Where(productionOrder => productionOrder.Number.StartsWith(stem))
            .Select(productionOrder => productionOrder.Number)
            .ToListAsync(cancellationToken);
        var max = numbers
            .Select(number => int.TryParse(number[stem.Length..], out var parsedNumber) ? parsedNumber : 0)
            .DefaultIfEmpty(0)
            .Max();
        return $"{stem}{max + 1:0000}";
    }

    /// <summary>Several numbers at once (for splits that create orders in one save).</summary>
    public async Task<Func<string>> NumberSourceAsync(string prefix, CancellationToken cancellationToken)
    {
        var first = await NextNumberAsync(prefix, cancellationToken);
        var stem = first[..first.LastIndexOf('-')];
        var next = int.Parse(first[(first.LastIndexOf('-') + 1)..]);
        return () => $"{stem}-{next++:0000}";
    }

    public async Task<Guid?> PlantOfWorkCenterAsync(Guid workCenterId, CancellationToken cancellationToken)
    {
        return await (from workCenter in dbContext.WorkCenters
                      join productionLine in dbContext.ProductionLines on workCenter.ProductionLineId equals productionLine.Id
                      join productionArea in dbContext.ProductionAreas on productionLine.ProductionAreaId equals productionArea.Id
                      join factory in dbContext.Factories on productionArea.FactoryId equals factory.Id
                      where workCenter.Id == workCenterId
                      select (Guid?)factory.PlantId).FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Guid?> PlantOfLineAsync(Guid lineId, CancellationToken cancellationToken)
    {
        return await (from productionLine in dbContext.ProductionLines
                      join productionArea in dbContext.ProductionAreas on productionLine.ProductionAreaId equals productionArea.Id
                      join factory in dbContext.Factories on productionArea.FactoryId equals factory.Id
                      where productionLine.Id == lineId
                      select (Guid?)factory.PlantId).FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>Work centers of a plant with their line code.</summary>
    public async Task<List<(Guid Id, string Code, string Name, string LineCode, Guid PlantId)>> WorkCentersAsync(
        Guid? plantId,
        CancellationToken cancellationToken)
    {
        var rows = await (from workCenter in dbContext.WorkCenters.AsNoTracking()
                          join productionLine in dbContext.ProductionLines on workCenter.ProductionLineId equals productionLine.Id
                          join productionArea in dbContext.ProductionAreas on productionLine.ProductionAreaId equals productionArea.Id
                          join factory in dbContext.Factories on productionArea.FactoryId equals factory.Id
                          where workCenter.IsActive && (plantId == null || factory.PlantId == plantId)
                          orderby workCenter.Code
                          select new
                          {
                              workCenter.Id,
                              workCenter.Code,
                              workCenter.Name,
                              LineCode = productionLine.Code,
                              factory.PlantId
                          }).ToListAsync(cancellationToken);
        return rows.Select(row => (row.Id, row.Code, row.Name, row.LineCode, row.PlantId)).ToList();
    }

    /// <summary>
    /// Parallel capacity units of each work center: the sum of the units of its active manufacturing resources,
    /// or its number of active machines, or 1.
    /// </summary>
    public async Task<Dictionary<Guid, int>> CapacityUnitsAsync(
        IEnumerable<Guid> workCenterIds,
        CancellationToken cancellationToken)
    {
        var ids = workCenterIds.Distinct().ToList();
        var resources = await dbContext.Resources
            .AsNoTracking()
            .Where(manufacturingResource => manufacturingResource.IsActive
                && manufacturingResource.WorkCenterId != null
                && ids.Contains(manufacturingResource.WorkCenterId.Value))
            .GroupBy(manufacturingResource => manufacturingResource.WorkCenterId!.Value)
            .Select(manufacturingResourceGroup => new
            {
                manufacturingResourceGroup.Key,
                Units = manufacturingResourceGroup.Sum(manufacturingResource => manufacturingResource.Units)
            })
            .ToDictionaryAsync(resource => resource.Key, resource => resource.Units, cancellationToken);
        var machines = await dbContext.Machines
            .AsNoTracking()
            .Where(machine => machine.IsActive && ids.Contains(machine.WorkCenterId))
            .GroupBy(machine => machine.WorkCenterId)
            .Select(machineGroup => new { machineGroup.Key, Count = machineGroup.Count() })
            .ToDictionaryAsync(machine => machine.Key, machine => machine.Count, cancellationToken);
        return ids.ToDictionary(
            id => id,
            id => resources.TryGetValue(id, out var resourceUnits) && resourceUnits > 0 ? resourceUnits
            : machines.TryGetValue(id, out var machineUnits) && machineUnits > 0 ? machineUnits
            : 1);
    }

    public async Task<Dictionary<Guid, string>> CodesAsync<T>(
        IQueryable<T> set,
        IEnumerable<Guid?> ids,
        Func<IQueryable<T>, List<Guid>, Task<Dictionary<Guid, string>>> query)
    {
        var list = ids
            .Where(optionalId => optionalId is not null)
            .Select(optionalId => optionalId!.Value)
            .Distinct()
            .ToList();
        return list.Count == 0 ? [] : await query(set, list);
    }

    public async Task<Dictionary<Guid, string>> WorkCenterCodesAsync(
        IEnumerable<Guid?> ids,
        CancellationToken cancellationToken)
    {
        return await CodesAsync(
            dbContext.WorkCenters.AsNoTracking(),
            ids,
            (
                workCenterQuery,
                idList) => workCenterQuery
                    .Where(workCenter => idList.Contains(workCenter.Id))
                    .ToDictionaryAsync(workCenter => workCenter.Id, workCenter => workCenter.Code, cancellationToken));
    }

    public async Task<Dictionary<Guid, string>> MachineCodesAsync(
        IEnumerable<Guid?> ids,
        CancellationToken cancellationToken)
    {
        return await CodesAsync(
            dbContext.Machines.AsNoTracking(),
            ids,
            (
                machineQuery,
                idList) => machineQuery
                    .Where(machine => idList.Contains(machine.Id))
                    .ToDictionaryAsync(machine => machine.Id, machine => machine.Code, cancellationToken));
    }

    public async Task<Dictionary<Guid, string>> OperatorNamesAsync(
        IEnumerable<Guid?> ids,
        CancellationToken cancellationToken)
    {
        return await CodesAsync(
            dbContext.Operators.AsNoTracking(),
            ids,
            (
                operatorQuery,
                idList) => operatorQuery
                    .Where(@operator => idList.Contains(@operator.Id))
                    .ToDictionaryAsync(
                        @operator => @operator.Id,
                        @operator => @operator.FirstName + " " + @operator.LastName,
                        cancellationToken));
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

    public async Task<Dictionary<Guid, (string Code, string Name)>> ProductsAsync(
        IEnumerable<Guid> ids,
        CancellationToken cancellationToken)
    {
        var list = ids.Distinct().ToList();
        return await dbContext.Products
            .AsNoTracking()
            .Where(product => list.Contains(product.Id))
            .ToDictionaryAsync(product => product.Id, product => (product.Code, product.Name), cancellationToken);
    }
}
