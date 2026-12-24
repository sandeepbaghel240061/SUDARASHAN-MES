using MES.Application.Abstractions;
using MES.Domain.Inventory;
using MES.Domain.Production;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Production;

public interface IOrderReadinessService
{
    /// <summary>Checks material, equipment, tools, engineering revisions and dates of an order without changing anything.</summary>
    Task<OrderReadinessDto> CheckAsync(
        Guid orderId,
        bool requireMaterialAvailability = false,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// The check before an order is released to the shop floor. It looks at:
/// <list type="bullet">
/// <item>material: the open quantity of every component against the free stock of the plant (lots that are
/// quarantined, blocked, expired or rejected are not free);</item>
/// <item>equipment and tools: every installed readiness check (maintenance: equipment down or under maintenance,
/// calibration, tool life) for the machine planned by each operation;</item>
/// <item>engineering: a newer released routing revision than the one the order copied;</item>
/// <item>dates: due date already passed, order not scheduled.</item>
/// </list>
/// The operator is not checked, because the operator is chosen when the operation starts.
/// </summary>
internal sealed class OrderReadinessService(
    ProductionData data,
    IAccessGuard guard,
    IClock clock,
    IEnumerable<IOperationReadinessCheck> readinessChecks) : IOrderReadinessService
{
    private IApplicationDbContext Db => data.Db;

    public async Task<OrderReadinessDto> CheckAsync(
        Guid orderId,
        bool requireMaterialAvailability = false,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Read, cancellationToken);
        var order = await data.LoadAsync(orderId, cancellationToken, tracking: false);
        var items = new List<OrderReadinessItemDto>();

        await CheckMaterialAsync(order, requireMaterialAvailability, items, cancellationToken);
        await CheckResourcesAsync(order, items, cancellationToken);
        await CheckRoutingRevisionAsync(order, items, cancellationToken);
        CheckDates(order, items);

        var blockingCount = items.Count(item => item.Severity == ReadinessSeverity.Blocking);
        var warningCount = items.Count(item => item.Severity == ReadinessSeverity.Warning);
        return new OrderReadinessDto(
            order.Id,
            order.Number,
            blockingCount == 0,
            blockingCount,
            warningCount,
            items
                .OrderByDescending(item => item.Severity)
                .ThenBy(item => item.Category)
                .ToList(),
            clock.UtcNow);
    }

    private async Task CheckMaterialAsync(
        ProductionOrder order,
        bool requireMaterialAvailability,
        List<OrderReadinessItemDto> items,
        CancellationToken cancellationToken)
    {
        var openComponents = order.Components
            .Where(component => component.OpenQuantity > 0)
            .ToList();
        if (openComponents.Count == 0)
        {
            return;
        }
        var materialIds = openComponents.Select(component => component.MaterialId).Distinct().ToList();
        var freeStockByMaterial = await FreeStockByMaterialAsync(order.PlantId, materialIds, cancellationToken);
        var materialCodes = await Db.Materials
            .AsNoTracking()
            .Where(material => materialIds.Contains(material.Id))
            .ToDictionaryAsync(material => material.Id, material => material.Code, cancellationToken);
        var unitCodes = await data.UomCodesAsync(cancellationToken);

        var severityOfShortage = requireMaterialAvailability ? ReadinessSeverity.Blocking : ReadinessSeverity.Warning;
        var requiredByMaterial = openComponents
            .GroupBy(component => component.MaterialId)
            .ToDictionary(group => group.Key, group => group.Sum(component => component.OpenQuantity));
        foreach (var materialRequirement in requiredByMaterial)
        {
            var materialCode = materialCodes.GetValueOrDefault(materialRequirement.Key, "?");
            var freeQuantity = freeStockByMaterial.GetValueOrDefault(materialRequirement.Key, 0m);
            var firstComponent = openComponents.First(component => component.MaterialId == materialRequirement.Key);
            var unitCode = unitCodes.GetValueOrDefault(firstComponent.UomId, "");
            if (freeQuantity >= materialRequirement.Value)
            {
                continue;
            }
            var shortage = materialRequirement.Value - freeQuantity;
            var criticalNote = openComponents.Any(
                component => component.MaterialId == materialRequirement.Key && component.IsCritical)
                ? " (critical component)"
                : "";
            items.Add(new OrderReadinessItemDto(
                "Material",
                severityOfShortage,
                $"Material {materialCode}{criticalNote}: {materialRequirement.Value:0.###} {unitCode} needed, "
                + $"{freeQuantity:0.###} {unitCode} free in the plant, {shortage:0.###} {unitCode} short.",
                firstComponent.OperationNumber,
                materialCode));
        }
    }

    private async Task<Dictionary<Guid, decimal>> FreeStockByMaterialAsync(
        Guid plantId,
        IReadOnlyCollection<Guid> materialIds,
        CancellationToken cancellationToken)
    {
        var notFreeLotIds = await Db.MaterialLots
            .AsNoTracking()
            .Where(lot => materialIds.Contains(lot.MaterialId) && lot.Status != LotStatus.Released)
            .Select(lot => lot.Id)
            .ToListAsync(cancellationToken);
        var balances = await Db.StockBalances
            .AsNoTracking()
            .Where(balance => balance.PlantId == plantId && materialIds.Contains(balance.MaterialId))
            .Select(balance => new { balance.MaterialId, balance.LotId, balance.Quantity })
            .ToListAsync(cancellationToken);
        return balances
            .Where(balance => balance.LotId is null || !notFreeLotIds.Contains(balance.LotId.Value))
            .GroupBy(balance => balance.MaterialId)
            .ToDictionary(group => group.Key, group => group.Sum(balance => balance.Quantity));
    }

    private async Task CheckResourcesAsync(
        ProductionOrder order,
        List<OrderReadinessItemDto> items,
        CancellationToken cancellationToken)
    {
        foreach (var operation in order.Operations.OrderBy(orderOperation => orderOperation.OperationNumber))
        {
            var context = new OperationResourceContext(
                order,
                operation,
                operation.MachineId,
                null,
                IsStart: true,
                IsPreview: true);
            foreach (var readinessCheck in readinessChecks)
            {
                var problems = await readinessCheck.ProblemsAsync(context, cancellationToken);
                foreach (var problem in problems)
                {
                    items.Add(new OrderReadinessItemDto(
                        "Equipment and tools",
                        ReadinessSeverity.Blocking,
                        $"Operation {operation.OperationNumber} {operation.Name}: {problem}",
                        operation.OperationNumber));
                }
            }
        }
    }

    private async Task CheckRoutingRevisionAsync(
        ProductionOrder order,
        List<OrderReadinessItemDto> items,
        CancellationToken cancellationToken)
    {
        if (order.Status is not (OrderStatus.Created or OrderStatus.Released))
        {
            return;
        }
        var routing = await data.LoadRoutingAsync(order.RoutingId, cancellationToken);
        var effectiveRevision = routing.EffectiveRevision(clock.UtcNow);
        if (effectiveRevision is not null && effectiveRevision.Id != order.RoutingRevisionId)
        {
            items.Add(new OrderReadinessItemDto(
                "Engineering",
                ReadinessSeverity.Information,
                $"Routing {routing.Code} has a newer released revision ({effectiveRevision.RevisionCode}) than the one "
                + "this order was created with. The order keeps its own copy of the operations."));
        }
    }

    private void CheckDates(ProductionOrder order, List<OrderReadinessItemDto> items)
    {
        var now = clock.UtcNow;
        if (order.DueDate is { } dueDate && dueDate < now)
        {
            items.Add(new OrderReadinessItemDto(
                "Dates",
                ReadinessSeverity.Warning,
                $"The due date {dueDate:yyyy-MM-dd HH:mm} has already passed."));
        }
        if (order.ScheduledStart is null)
        {
            items.Add(new OrderReadinessItemDto(
                "Dates",
                ReadinessSeverity.Information,
                "The order is not scheduled yet."));
        }
        else if (order.DueDate is { } due && order.ScheduledEnd is { } scheduledEnd && scheduledEnd > due)
        {
            items.Add(new OrderReadinessItemDto(
                "Dates",
                ReadinessSeverity.Warning,
                $"The schedule ends {scheduledEnd:yyyy-MM-dd HH:mm}, after the due date {due:yyyy-MM-dd HH:mm}."));
        }
    }
}
