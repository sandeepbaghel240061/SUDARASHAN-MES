using MES.Application.Abstractions;
using MES.Domain.Production;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Production;

public interface IProductionMonitoringService
{
    Task<ProductionOverviewDto> OverviewAsync(Guid? plantId, CancellationToken cancellationToken = default);
    /// <summary>Work in process per work center: queued and running operations of released orders.</summary>
    Task<IReadOnlyList<WipDto>> WipAsync(Guid? plantId, CancellationToken cancellationToken = default);

    /// <summary>Production history: confirmations (including reversals) filtered by time, work center, order or product.</summary>
    Task<PagedResult<ConfirmationDto>> HistoryAsync(
        PageRequest page,
        HistoryFilter filter,
        CancellationToken cancellationToken = default);
}

internal sealed class ProductionMonitoringService(
    ProductionData data,
    ProductionMapper mapper,
    IAccessGuard guard,
    IClock clock) : IProductionMonitoringService
{
    private IApplicationDbContext Db => data.Db;

    public async Task<ProductionOverviewDto> OverviewAsync(Guid? plantId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Read, cancellationToken);
        var now = clock.UtcNow;
        var dayStart = new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero);
        var productionOrderQuery = Db.ProductionOrders
            .AsNoTracking()
            .Where(productionOrder => plantId == null || productionOrder.PlantId == plantId);
        var counts = await productionOrderQuery
            .GroupBy(productionOrder => productionOrder.Status)
            .Select(productionOrderGroup => new { productionOrderGroup.Key, Count = productionOrderGroup.Count() })
            .ToDictionaryAsync(row => row.Key, row => row.Count, cancellationToken);
        var completedToday = await productionOrderQuery.CountAsync(
            productionOrder => productionOrder.ActualEnd >= dayStart
                && (productionOrder.Status == OrderStatus.Completed || productionOrder.Status == OrderStatus.Closed),
            cancellationToken);
        var late = await productionOrderQuery.CountAsync(
            productionOrder => productionOrder.DueDate < now
                && (productionOrder.Status == OrderStatus.Created
                    || productionOrder.Status == OrderStatus.Released
                    || productionOrder.Status == OrderStatus.InProgress
                    || productionOrder.Status == OrderStatus.OnHold),
            cancellationToken);
        var today = await productionOrderQuery
            .SelectMany(productionOrder => productionOrder.Confirmations)
            .Where(productionConfirmation => productionConfirmation.ConfirmedAtUtc >= dayStart)
            .GroupBy(_ => 1)
            .Select(productionConfirmationGroup => new
            {
                Good = productionConfirmationGroup.Sum(productionConfirmation => productionConfirmation.GoodQuantity),
                Scrap = productionConfirmationGroup.Sum(productionConfirmation => productionConfirmation.ScrapQuantity),
                Rework = productionConfirmationGroup.Sum(
                    productionConfirmation => productionConfirmation.ReworkQuantity)
            })
            .FirstOrDefaultAsync(cancellationToken);
        return new ProductionOverviewDto(
            counts.GetValueOrDefault(OrderStatus.Created),
            counts.GetValueOrDefault(OrderStatus.Released),
            counts.GetValueOrDefault(OrderStatus.InProgress),
            counts.GetValueOrDefault(OrderStatus.OnHold),
            completedToday,
            late,
            today?.Good ?? 0,
            today?.Scrap ?? 0,
            today?.Rework ?? 0);
    }

    public async Task<IReadOnlyList<WipDto>> WipAsync(Guid? plantId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Read, cancellationToken);
        var active = new[] { OperationStatus.Ready, OperationStatus.Running, OperationStatus.Paused };
        var orders = await data.OrdersWithOperations()
            .Where(productionOrder => (plantId == null || productionOrder.PlantId == plantId)
                && (productionOrder.Status == OrderStatus.Released
                    || productionOrder.Status == OrderStatus.InProgress
                    || productionOrder.Status == OrderStatus.OnHold))
            .ToListAsync(cancellationToken);
        var rows = orders
            .SelectMany(productionOrder => productionOrder.Operations
                .Where(orderOperation => orderOperation.WorkCenterId != null && active.Contains(orderOperation.Status))
                .Select(orderOperation => (productionOrder, orderOperation)))
            .ToList();
        var items = await mapper.DispatchItemsAsync(rows, clock.UtcNow, cancellationToken);
        var workCenterIds = items.Select(dispatchItemDto => dispatchItemDto.WorkCenterId!.Value).Distinct().ToList();
        var workCenterInfo = await Db.WorkCenters
            .AsNoTracking()
            .Where(workCenter => workCenterIds.Contains(workCenter.Id))
            .ToDictionaryAsync(
                workCenter => workCenter.Id,
                workCenter => new { workCenter.Code, workCenter.Name },
                cancellationToken);
        return items
            .GroupBy(dispatchItemDto => dispatchItemDto.WorkCenterId!.Value)
            .Select(dispatchItemDtoGroup => new WipDto(
                dispatchItemDtoGroup.Key,
                workCenterInfo[dispatchItemDtoGroup.Key].Code,
                workCenterInfo[dispatchItemDtoGroup.Key].Name,
                dispatchItemDtoGroup.Count(dispatchItemDto => dispatchItemDto.Status == OperationStatus.Ready),
                dispatchItemDtoGroup.Count(
                    dispatchItemDto => dispatchItemDto.Status is OperationStatus.Running or OperationStatus.Paused),
                dispatchItemDtoGroup.Sum(dispatchItemDto => dispatchItemDto.WipQuantity),
                ShopFloorService.Order(dispatchItemDtoGroup).ToList()))
            .OrderBy(wipDto => wipDto.WorkCenterCode)
            .ToList();
    }

    public async Task<PagedResult<ConfirmationDto>> HistoryAsync(
        PageRequest page,
        HistoryFilter filter,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Read, cancellationToken);
        var rowQuery = from productionOrder in Db.ProductionOrders.AsNoTracking()
                from confirmation in productionOrder.Confirmations
                join product in Db.Products on productionOrder.ProductId equals product.Id
                select new
                {
                    Confirmation = confirmation,
                    productionOrder.Number,
                    ProductCode = product.Code,
                    productionOrder.ProductId
                };
        if (filter.From is { } from)
        {
            rowQuery = rowQuery.Where(row => row.Confirmation.ConfirmedAtUtc >= from);
        }
        if (filter.To is { } to)
        {
            rowQuery = rowQuery.Where(row => row.Confirmation.ConfirmedAtUtc < to);
        }
        if (filter.WorkCenterId is { } workCenterId)
        {
            rowQuery = rowQuery.Where(row => row.Confirmation.WorkCenterId == workCenterId);
        }
        if (filter.OrderId is { } orderId)
        {
            rowQuery = rowQuery.Where(row => row.Confirmation.ProductionOrderId == orderId);
        }
        if (filter.ProductId is { } productId)
        {
            rowQuery = rowQuery.Where(row => row.ProductId == productId);
        }
        var total = await rowQuery.CountAsync(cancellationToken);
        var rows = await rowQuery
            .OrderByDescending(row => row.Confirmation.ConfirmedAtUtc)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .ToListAsync(cancellationToken);
        var orders = rows
            .GroupBy(row => row.Confirmation.ProductionOrderId)
            .ToDictionary(
                rowGroup => rowGroup.Key,
                rowGroup => (rowGroup.First().Number, (string?)rowGroup.First().ProductCode));
        var items = await mapper.ConfirmationsAsync(rows.Select(row => row.Confirmation), orders, cancellationToken);
        return new PagedResult<ConfirmationDto>(items, total, page.SafePage, page.SafePageSize);
    }
}
