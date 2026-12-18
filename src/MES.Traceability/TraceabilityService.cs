using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Inventory;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Traceability;

public interface ITraceabilityService
{
    /// <summary>Lots, serial numbers and production orders whose number contains the text.</summary>
    Task<IReadOnlyList<TraceSearchResultDto>> SearchAsync(string? text, CancellationToken cancellationToken = default);

    Task<TraceResultDto> TraceAsync(
        TraceNodeKind kind,
        Guid id,
        TraceDirection direction,
        CancellationToken cancellationToken = default);

    Task<OrderGenealogyDto> OrderGenealogyAsync(Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>Everything that a suspect lot or serial number reached: orders, lots and serial numbers, with stock.</summary>
    Task<RecallDto> RecallAsync(TraceNodeKind kind, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Blocks the suspect item and every lot and serial number in stock that it reached.</summary>
    Task<BlockAffectedResultDto> BlockAffectedAsync(
        BlockAffectedRequest request,
        CancellationToken cancellationToken = default);
}

/// <summary>Genealogy (backward and forward traces), order genealogy and recall analysis.</summary>
internal sealed class TraceabilityService(
    IApplicationDbContext dbContext,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock) : ITraceabilityService
{
    public async Task<IReadOnlyList<TraceSearchResultDto>> SearchAsync(
        string? text,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Traceability.Read, cancellationToken);
        if (string.IsNullOrWhiteSpace(text))
        {
            return [];
        }
        var pattern = QueryExtensions.LikePattern(text);
        var lots = await (from lot in dbContext.MaterialLots.AsNoTracking()
                          join material in dbContext.Materials.AsNoTracking() on lot.MaterialId equals material.Id
                          where EF.Functions.Like(lot.LotNumber.ToUpper(), pattern, "\\")
                              || (lot.SupplierLotNumber != null
                                  && EF.Functions.Like(lot.SupplierLotNumber.ToUpper(), pattern, "\\"))
                          orderby lot.LotNumber
                          select new TraceSearchResultDto(
                              TraceNodeKind.Lot,
                              lot.Id,
                              lot.LotNumber,
                              material.Code + " " + material.Name,
                              lot.Status.ToString()))
            .Take(25)
            .ToListAsync(cancellationToken);
        var serialNumbers = await (from serialUnit in dbContext.SerialUnits.AsNoTracking()
                                   join material in dbContext.Materials.AsNoTracking()
                                       on serialUnit.MaterialId equals material.Id
                                   where EF.Functions.Like(serialUnit.SerialNumber.ToUpper(), pattern, "\\")
                                   orderby serialUnit.SerialNumber
                                   select new TraceSearchResultDto(
                                       TraceNodeKind.Serial,
                                       serialUnit.Id,
                                       serialUnit.SerialNumber,
                                       material.Code + " " + material.Name,
                                       serialUnit.Status.ToString()))
            .Take(25)
            .ToListAsync(cancellationToken);
        var orders = await (from order in dbContext.ProductionOrders.AsNoTracking()
                            join product in dbContext.Products.AsNoTracking() on order.ProductId equals product.Id
                            where EF.Functions.Like(order.Number.ToUpper(), pattern, "\\")
                                || (order.BatchNumber != null && EF.Functions.Like(order.BatchNumber.ToUpper(), pattern, "\\"))
                            orderby order.Number
                            select new TraceSearchResultDto(
                                TraceNodeKind.Order,
                                order.Id,
                                order.Number,
                                product.Code + " " + product.Name,
                                order.Status.ToString()))
            .Take(25)
            .ToListAsync(cancellationToken);
        var results = new List<TraceSearchResultDto>();
        results.AddRange(lots);
        results.AddRange(serialNumbers);
        results.AddRange(orders);
        return results;
    }

    public async Task<TraceResultDto> TraceAsync(
        TraceNodeKind kind,
        Guid id,
        TraceDirection direction,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Traceability.Read, cancellationToken);
        EnsureTraceableKind(kind);
        var tracer = new GenealogyTracer(new DatabaseGenealogySource(dbContext));
        var root = await tracer.TraceAsync(kind, id, direction, cancellationToken)
            ?? throw new NotFoundException(kind == TraceNodeKind.Lot ? "Lot" : "Serial number", id);
        return new TraceResultDto(direction, root, tracer.NodeCount, tracer.IsTruncated);
    }

    public async Task<OrderGenealogyDto> OrderGenealogyAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Traceability.Read, cancellationToken);
        var source = new DatabaseGenealogySource(dbContext);
        var order = await source.OrderAsync(orderId, cancellationToken)
            ?? throw new NotFoundException("Production order", orderId);
        var consumedNodes = new List<TraceNodeDto>();
        foreach (var consumption in await source.ConsumedByOrderAsync(orderId, cancellationToken))
        {
            var tracer = new GenealogyTracer(source);
            var node = await tracer.TraceAsync(
                consumption.Item.Kind,
                consumption.Item.Id,
                TraceDirection.Backward,
                cancellationToken);
            if (node is not null)
            {
                consumedNodes.Add(node with { Quantity = consumption.Quantity, UomCode = consumption.Item.UomCode });
            }
        }
        var producedNodes = new List<TraceNodeDto>();
        foreach (var output in await source.OutputsOfOrderAsync(orderId, cancellationToken))
        {
            var tracer = new GenealogyTracer(source);
            var node = await tracer.TraceAsync(output.Kind, output.Id, TraceDirection.Forward, cancellationToken);
            if (node is not null)
            {
                producedNodes.Add(node);
            }
        }
        return new OrderGenealogyDto(order.Id, order.Number, order.ProductCode, order.Status, consumedNodes, producedNodes);
    }

    public async Task<RecallDto> RecallAsync(TraceNodeKind kind, Guid id, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Traceability.Read, cancellationToken);
        var (tracer, root) = await ForwardTraceAsync(kind, id, cancellationToken);

        var orderIds = tracer.OrdersReached.Distinct().ToList();
        var orders = await (from order in dbContext.ProductionOrders.AsNoTracking()
                            join product in dbContext.Products.AsNoTracking().IgnoreQueryFilters()
                                on order.ProductId equals product.Id
                            where orderIds.Contains(order.Id)
                            orderby order.Number
                            select new RecallOrderDto(order.Id, order.Number, product.Code, order.Status.ToString()))
            .ToListAsync(cancellationToken);

        var reachedLotIds = tracer.ItemsReached
            .Where(item => item.Kind == TraceNodeKind.Lot)
            .Select(item => item.Id)
            .Distinct()
            .ToList();
        if (kind == TraceNodeKind.Lot)
        {
            reachedLotIds.Insert(0, id);
        }
        var lotRows = await LotRowsAsync(reachedLotIds, cancellationToken);

        // Serial numbers: those reached directly, and those inside the reached lots.
        var reachedSerialIds = tracer.ItemsReached
            .Where(item => item.Kind == TraceNodeKind.Serial)
            .Select(item => item.Id)
            .ToList();
        if (kind == TraceNodeKind.Serial)
        {
            reachedSerialIds.Add(id);
        }
        var serialRows = await SerialRowsAsync(reachedSerialIds, reachedLotIds, cancellationToken);

        return new RecallDto(kind, id, root.Title, orders, lotRows, serialRows, tracer.IsTruncated);
    }

    public async Task<BlockAffectedResultDto> BlockAffectedAsync(
        BlockAffectedRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Traceability.Read, cancellationToken);
        await guard.DemandAsync(Permissions.Inventory.Release, cancellationToken);
        var reason = (request.Reason ?? string.Empty).Trim();
        if (reason.Length == 0)
        {
            throw new ValidationFailedException("reason", "Give the reason for the block (for example the recall number).");
        }
        var recall = await RecallAsync(request.Kind, request.Id, cancellationToken);
        var lotIds = recall.Lots.Select(lot => lot.LotId).ToList();
        var serialIds = recall.SerialNumbers.Select(serialNumber => serialNumber.SerialUnitId).ToList();
        var lots = await dbContext.MaterialLots.Where(lot => lotIds.Contains(lot.Id)).ToListAsync(cancellationToken);
        var serialUnits = await dbContext.SerialUnits
            .Where(serialUnit => serialIds.Contains(serialUnit.Id))
            .ToListAsync(cancellationToken);
        var now = clock.UtcNow;
        var lotsBlocked = 0;
        var serialNumbersBlocked = 0;
        var alreadyHeld = 0;
        foreach (var lot in lots)
        {
            if (lot.Status is LotStatus.Quarantine or LotStatus.Released)
            {
                lot.ChangeStatus(LotStatus.Blocked, reason, now, guard.ActorName);
                lotsBlocked = lotsBlocked + 1;
            }
            else
            {
                alreadyHeld = alreadyHeld + 1;
            }
        }
        foreach (var serialUnit in serialUnits)
        {
            if (serialUnit.Status == SerialStatus.InStock)
            {
                serialUnit.Block(reason);
                serialNumbersBlocked = serialNumbersBlocked + 1;
            }
            else
            {
                alreadyHeld = alreadyHeld + 1;
            }
        }
        audit.Record(
            AuditAction.BusinessEvent,
            request.Kind == TraceNodeKind.Lot ? nameof(MaterialLot) : nameof(SerialUnit),
            request.Id.ToString(),
            $"Recall block from {recall.SourceTitle}: {lotsBlocked} lots and {serialNumbersBlocked} serial numbers blocked ({reason})");
        await dbContext.SaveChangesAsync(cancellationToken);
        return new BlockAffectedResultDto(lotsBlocked, serialNumbersBlocked, alreadyHeld);
    }

    // ---- helpers --------------------------------------------------------------------------------

    private async Task<(GenealogyTracer Tracer, TraceNodeDto Root)> ForwardTraceAsync(
        TraceNodeKind kind,
        Guid id,
        CancellationToken cancellationToken)
    {
        EnsureTraceableKind(kind);
        var tracer = new GenealogyTracer(new DatabaseGenealogySource(dbContext));
        var root = await tracer.TraceAsync(kind, id, TraceDirection.Forward, cancellationToken)
            ?? throw new NotFoundException(kind == TraceNodeKind.Lot ? "Lot" : "Serial number", id);
        return (tracer, root);
    }

    private static void EnsureTraceableKind(TraceNodeKind kind)
    {
        if (kind is not (TraceNodeKind.Lot or TraceNodeKind.Serial))
        {
            throw new ValidationFailedException("kind", "Trace a lot or a serial number.");
        }
    }

    private async Task<List<RecallLotDto>> LotRowsAsync(List<Guid> lotIds, CancellationToken cancellationToken)
    {
        var lots = await (from lot in dbContext.MaterialLots.AsNoTracking()
                          join material in dbContext.Materials.AsNoTracking().IgnoreQueryFilters()
                              on lot.MaterialId equals material.Id
                          join unit in dbContext.UnitsOfMeasure.AsNoTracking() on material.BaseUomId equals unit.Id
                          where lotIds.Contains(lot.Id)
                          select new
                          {
                              lot.Id,
                              lot.LotNumber,
                              MaterialCode = material.Code,
                              MaterialName = material.Name,
                              lot.Status,
                              UomCode = unit.Code,
                          })
            .ToListAsync(cancellationToken);
        var stock = await (from balance in dbContext.StockBalances.AsNoTracking()
                           join location in dbContext.StorageLocations.AsNoTracking()
                               on balance.StorageLocationId equals location.Id
                           join warehouse in dbContext.Warehouses.AsNoTracking() on balance.WarehouseId equals warehouse.Id
                           where balance.LotId != null && lotIds.Contains(balance.LotId.Value) && balance.Quantity > 0
                           select new
                           {
                               LotId = balance.LotId!.Value,
                               balance.Quantity,
                               Location = warehouse.Code + "/" + location.Code,
                           })
            .ToListAsync(cancellationToken);
        var rows = new List<RecallLotDto>();
        foreach (var lot in lots.OrderBy(lot => lotIds.IndexOf(lot.Id)))
        {
            var stockOfLot = stock.Where(row => row.LotId == lot.Id).ToList();
            rows.Add(new RecallLotDto(
                lot.Id,
                lot.LotNumber,
                lot.MaterialCode,
                lot.MaterialName,
                lot.Status,
                stockOfLot.Sum(row => row.Quantity),
                lot.UomCode,
                stockOfLot.Select(row => $"{row.Location}: {row.Quantity:0.######}").ToList()));
        }
        return rows;
    }

    private async Task<List<RecallSerialDto>> SerialRowsAsync(
        List<Guid> serialIds,
        List<Guid> lotIds,
        CancellationToken cancellationToken)
    {
        var rows = await (from serialUnit in dbContext.SerialUnits.AsNoTracking()
                          join material in dbContext.Materials.AsNoTracking().IgnoreQueryFilters()
                              on serialUnit.MaterialId equals material.Id
                          join locationJoin in dbContext.StorageLocations.AsNoTracking()
                              on serialUnit.StorageLocationId equals locationJoin.Id into locations
                          from location in locations.DefaultIfEmpty()
                          join orderJoin in dbContext.ProductionOrders.AsNoTracking()
                              on serialUnit.ConsumedByOrderId equals orderJoin.Id into orders
                          from consumingOrder in orders.DefaultIfEmpty()
                          where serialIds.Contains(serialUnit.Id)
                              || (serialUnit.LotId != null && lotIds.Contains(serialUnit.LotId.Value))
                          orderby serialUnit.SerialNumber
                          select new RecallSerialDto(
                              serialUnit.Id,
                              serialUnit.SerialNumber,
                              material.Code,
                              serialUnit.Status,
                              location == null ? null : location.Code,
                              consumingOrder == null ? null : consumingOrder.Number))
            .Take(5000)
            .ToListAsync(cancellationToken);
        return rows;
    }
}
