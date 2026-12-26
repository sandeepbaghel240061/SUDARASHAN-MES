using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Inventory;
using MES.Domain.Organization;
using MES.Domain.Wms;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using MES.Warehouse;
using Microsoft.EntityFrameworkCore;

namespace MES.Wms;

public interface IWmsService
{
    // receiving
    Task<DeliveryDto> CreateDeliveryAsync(CreateDeliveryRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<DeliveryDto>> ListDeliveriesAsync(PageRequest page, DeliveryFilter filter, CancellationToken cancellationToken = default);
    Task<DeliveryDto> GetDeliveryAsync(Guid deliveryId, CancellationToken cancellationToken = default);
    Task<ReceiveLineResultDto> ReceiveLineAsync(Guid deliveryId, Guid lineId, ReceiveLineRequest request, CancellationToken cancellationToken = default);
    Task<DeliveryDto> CancelDeliveryAsync(Guid deliveryId, CancellationToken cancellationToken = default);

    // tasks (putaway, pick, replenishment)
    Task<PagedResult<WarehouseTaskDto>> ListTasksAsync(PageRequest page, WarehouseTaskFilter filter, CancellationToken cancellationToken = default);
    Task<WarehouseTaskDto> ClaimTaskAsync(Guid taskId, CancellationToken cancellationToken = default);
    Task<WarehouseTaskDto> CompleteTaskAsync(Guid taskId, CompleteTaskRequest request, CancellationToken cancellationToken = default);
    Task<WarehouseTaskDto> CancelTaskAsync(Guid taskId, CancelTaskRequest request, CancellationToken cancellationToken = default);

    // picking
    Task<PickListDto> CreateOrderPickListAsync(CreateOrderPickListRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<PickListDto>> ListPickListsAsync(PageRequest page, CancellationToken cancellationToken = default);
    Task<PickListDto> GetPickListAsync(Guid pickListId, CancellationToken cancellationToken = default);
    Task<PickListDto> CancelPickListAsync(Guid pickListId, CancellationToken cancellationToken = default);

    // rules
    Task<PutawayRuleDto> CreatePutawayRuleAsync(CreatePutawayRuleRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PutawayRuleDto>> ListPutawayRulesAsync(CancellationToken cancellationToken = default);
    Task DeactivatePutawayRuleAsync(Guid ruleId, CancellationToken cancellationToken = default);
    Task<ReplenishmentRuleDto> CreateReplenishmentRuleAsync(CreateReplenishmentRuleRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ReplenishmentRuleDto>> ListReplenishmentRulesAsync(CancellationToken cancellationToken = default);
    Task DeactivateReplenishmentRuleAsync(Guid ruleId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ReplenishmentRunLineDto>> RunReplenishmentAsync(CancellationToken cancellationToken = default);

    Task<WmsOverviewDto> OverviewAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Warehouse management on top of the inventory ledger: announced deliveries are received line by line, a putaway
/// task is suggested for every receipt, pick lists reserve stock for production orders (earliest expiry first),
/// replenishment rules keep line-side locations filled. Every stock move is done by completing a task, which posts
/// a transfer in the inventory ledger, so stock, genealogy and history stay in one place.
/// </summary>
internal sealed class WmsService(
    IApplicationDbContext db,
    IInventoryService inventoryService,
    IOrderMaterialService orderMaterialService,
    WmsLookup lookup,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock) : IWmsService
{
    // ---- receiving --------------------------------------------------------------------------------

    public async Task<DeliveryDto> CreateDeliveryAsync(CreateDeliveryRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Wms.Manage, cancellationToken);
        if (request.Lines is null || request.Lines.Count == 0)
        {
            throw new ValidationFailedException("lines", "A delivery needs at least one line.");
        }
        var receivingLocation = await lookup.LocationAsync(request.ReceivingLocationId, "receivingLocationId", cancellationToken);
        if (receivingLocation.IsBlocked)
        {
            throw new ValidationFailedException("receivingLocationId", $"Location {receivingLocation.Code} is blocked.");
        }
        var delivery = new InboundDelivery(
            request.DeliveryNumber,
            receivingLocation.PlantId,
            receivingLocation.Id,
            request.SupplierName,
            request.ReferenceNumber,
            request.ExpectedOnUtc);
        if (await db.InboundDeliveries.AnyAsync(existing => existing.DeliveryNumber == delivery.DeliveryNumber, cancellationToken))
        {
            throw new ConflictException($"Delivery {delivery.DeliveryNumber} already exists.");
        }
        var materials = await lookup.MaterialsAsync(request.Lines.Select(line => line.MaterialId), cancellationToken);
        var lineNumber = 0;
        foreach (var lineInput in request.Lines)
        {
            if (!materials.ContainsKey(lineInput.MaterialId))
            {
                throw new ValidationFailedException("lines", "A material of the delivery was not found.");
            }
            lineNumber += 1;
            db.InboundDeliveryLines.Add(new InboundDeliveryLine(delivery.Id, lineNumber, lineInput.MaterialId, lineInput.ExpectedQuantity));
        }
        db.InboundDeliveries.Add(delivery);
        audit.Record(AuditAction.BusinessEvent, nameof(InboundDelivery), delivery.Id.ToString(), $"Delivery {delivery.DeliveryNumber} announced");
        await db.SaveChangesAsync(cancellationToken);
        return await GetDeliveryAsync(delivery.Id, cancellationToken);
    }

    public async Task<PagedResult<DeliveryDto>> ListDeliveriesAsync(PageRequest page, DeliveryFilter filter, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Wms.Read, cancellationToken);
        var deliveries = db.InboundDeliveries.AsNoTracking();
        if (filter.Status is { } status)
        {
            deliveries = deliveries.Where(delivery => delivery.Status == status);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            deliveries = deliveries.Where(delivery => EF.Functions.Like(delivery.DeliveryNumber.ToUpper(), pattern, "\\"));
        }
        var total = await deliveries.CountAsync(cancellationToken);
        var pageOfDeliveries = await deliveries
            .OrderByDescending(delivery => delivery.CreatedAtUtc)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .ToListAsync(cancellationToken);
        var dtos = await ToDeliveryDtosAsync(pageOfDeliveries, cancellationToken);
        return new PagedResult<DeliveryDto>(dtos, total, page.SafePage, page.SafePageSize);
    }

    public async Task<DeliveryDto> GetDeliveryAsync(Guid deliveryId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Wms.Read, cancellationToken);
        var delivery = await db.InboundDeliveries.AsNoTracking().FirstOrDefaultAsync(existing => existing.Id == deliveryId, cancellationToken)
            ?? throw new NotFoundException(nameof(InboundDelivery), deliveryId);
        return (await ToDeliveryDtosAsync([delivery], cancellationToken)).Single();
    }

    public async Task<ReceiveLineResultDto> ReceiveLineAsync(Guid deliveryId, Guid lineId, ReceiveLineRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Wms.Operate, cancellationToken);
        var delivery = await db.InboundDeliveries.FirstOrDefaultAsync(existing => existing.Id == deliveryId, cancellationToken)
            ?? throw new NotFoundException(nameof(InboundDelivery), deliveryId);
        delivery.EnsureCanReceive();
        var line = await db.InboundDeliveryLines.FirstOrDefaultAsync(existing => existing.Id == lineId && existing.DeliveryId == deliveryId, cancellationToken)
            ?? throw new NotFoundException(nameof(InboundDeliveryLine), lineId);

        var tolerancePercent = await lookup.OverDeliveryTolerancePercentAsync(delivery.PlantId, cancellationToken);
        line.Receive(request.Quantity, tolerancePercent);

        // The goods receipt saves by itself (stock, lot and movement); the delivery line is saved right after.
        // If the receipt is refused (for example a missing lot number) nothing of the delivery changes.
        var receipt = await inventoryService.ReceiveGoodsAsync(
            new GoodsReceiptRequest(
                line.MaterialId,
                delivery.ReceivingLocationId,
                request.Quantity,
                request.LotNumber,
                null,
                null,
                delivery.DeliveryNumber,
                null,
                request.ExpiresOn,
                request.ReleaseOnReceipt,
                request.SerialNumbers,
                delivery.SupplierName is null ? null : $"Supplier {delivery.SupplierName}"),
            cancellationToken);

        var allLines = await db.InboundDeliveryLines.Where(existing => existing.DeliveryId == deliveryId).ToListAsync(cancellationToken);
        delivery.RefreshStatus(allLines);

        var suggestedLocationId = await SuggestPutawayLocationAsync(line.MaterialId, delivery.PlantId, delivery.ReceivingLocationId, cancellationToken);
        var putawayTask = new WarehouseTask(
            lookup.NewNumber("PUT"),
            WarehouseTaskType.Putaway,
            line.MaterialId,
            receipt.LotId,
            request.Quantity,
            delivery.ReceivingLocationId,
            suggestedLocationId,
            priority: 5,
            sourceReference: delivery.DeliveryNumber);
        putawayTask.LinkToDelivery(delivery.Id);
        db.WarehouseTasks.Add(putawayTask);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(InboundDelivery),
            delivery.Id.ToString(),
            $"Delivery {delivery.DeliveryNumber} line {line.LineNumber}: {request.Quantity:0.######} received");
        await db.SaveChangesAsync(cancellationToken);

        var deliveryDto = await GetDeliveryAsync(delivery.Id, cancellationToken);
        var taskDto = (await ToTaskDtosAsync([putawayTask], cancellationToken)).Single();
        return new ReceiveLineResultDto(deliveryDto, taskDto);
    }

    public async Task<DeliveryDto> CancelDeliveryAsync(Guid deliveryId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Wms.Manage, cancellationToken);
        var delivery = await db.InboundDeliveries.FirstOrDefaultAsync(existing => existing.Id == deliveryId, cancellationToken)
            ?? throw new NotFoundException(nameof(InboundDelivery), deliveryId);
        delivery.Cancel();
        audit.Record(AuditAction.BusinessEvent, nameof(InboundDelivery), delivery.Id.ToString(), $"Delivery {delivery.DeliveryNumber} cancelled");
        await db.SaveChangesAsync(cancellationToken);
        return await GetDeliveryAsync(deliveryId, cancellationToken);
    }

    /// <summary>
    /// Where goods should go: the active putaway rule with the lowest priority number whose location is free and in
    /// the same plant; else a location of the plant that already holds the material; else the first free bin or shelf.
    /// If nothing fits, the goods stay in the receiving location.
    /// </summary>
    internal async Task<Guid> SuggestPutawayLocationAsync(Guid materialId, Guid plantId, Guid receivingLocationId, CancellationToken cancellationToken)
    {
        var rules = await db.PutawayRules.AsNoTracking()
            .Where(rule => rule.MaterialId == materialId && rule.IsActive)
            .OrderBy(rule => rule.Priority)
            .ToListAsync(cancellationToken);
        var ruleLocations = await lookup.LocationsAsync(rules.Select(rule => rule.StorageLocationId), cancellationToken);
        foreach (var rule in rules)
        {
            if (ruleLocations.TryGetValue(rule.StorageLocationId, out var ruleLocation) && !ruleLocation.IsBlocked && ruleLocation.PlantId == plantId)
            {
                return ruleLocation.Id;
            }
        }

        var holdingLocationIds = await db.StockBalances.AsNoTracking()
            .Where(balance => balance.MaterialId == materialId && balance.PlantId == plantId && balance.Quantity > 0 && balance.StorageLocationId != receivingLocationId)
            .Select(balance => balance.StorageLocationId)
            .Distinct()
            .ToListAsync(cancellationToken);
        var holdingLocations = await lookup.LocationsAsync(holdingLocationIds, cancellationToken);
        var holdingStoragePlace = holdingLocations.Values
            .Where(location => !location.IsBlocked && location.Type is StorageLocationType.Bin or StorageLocationType.Shelf or StorageLocationType.Rack)
            .OrderBy(location => location.Code)
            .FirstOrDefault();
        if (holdingStoragePlace is not null)
        {
            return holdingStoragePlace.Id;
        }

        var firstFreeStoragePlace = await (from location in db.StorageLocations.AsNoTracking()
                                           join warehouse in db.Warehouses.AsNoTracking() on location.WarehouseId equals warehouse.Id
                                           where warehouse.PlantId == plantId
                                                 && !location.IsBlocked
                                                 && (location.Type == StorageLocationType.Bin || location.Type == StorageLocationType.Shelf)
                                           orderby location.Code
                                           select location.Id)
            .FirstOrDefaultAsync(cancellationToken);
        return firstFreeStoragePlace == Guid.Empty ? receivingLocationId : firstFreeStoragePlace;
    }

    // ---- tasks ------------------------------------------------------------------------------------

    public async Task<PagedResult<WarehouseTaskDto>> ListTasksAsync(PageRequest page, WarehouseTaskFilter filter, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Wms.Read, cancellationToken);
        var tasks = db.WarehouseTasks.AsNoTracking();
        if (filter.Type is { } type)
        {
            tasks = tasks.Where(task => task.Type == type);
        }
        if (filter.Status is { } status)
        {
            tasks = tasks.Where(task => task.Status == status);
        }
        if (filter.OnlyOpen)
        {
            tasks = tasks.Where(task => task.Status == WarehouseTaskStatus.Open || task.Status == WarehouseTaskStatus.InProgress);
        }
        if (!string.IsNullOrWhiteSpace(filter.AssignedTo))
        {
            var assignedTo = filter.AssignedTo;
            tasks = tasks.Where(task => task.AssignedTo == assignedTo);
        }
        var total = await tasks.CountAsync(cancellationToken);
        var pageOfTasks = await tasks
            .OrderBy(task => task.Priority)
            .ThenBy(task => task.CreatedAtUtc)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .ToListAsync(cancellationToken);
        return new PagedResult<WarehouseTaskDto>(await ToTaskDtosAsync(pageOfTasks, cancellationToken), total, page.SafePage, page.SafePageSize);
    }

    public async Task<WarehouseTaskDto> ClaimTaskAsync(Guid taskId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Wms.Operate, cancellationToken);
        var task = await LoadTaskAsync(taskId, cancellationToken);
        task.Claim(guard.ActorName);
        await db.SaveChangesAsync(cancellationToken);
        return (await ToTaskDtosAsync([task], cancellationToken)).Single();
    }

    public async Task<WarehouseTaskDto> CompleteTaskAsync(Guid taskId, CompleteTaskRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Wms.Operate, cancellationToken);
        var task = await LoadTaskAsync(taskId, cancellationToken);
        if (!task.IsOpenWork)
        {
            throw new ConflictException($"Task {task.TaskNumber} is {task.Status.ToString().ToLowerInvariant()}.");
        }
        if (request.ActualToLocationId is { } actualLocationId && actualLocationId != task.ToLocationId)
        {
            var actualLocation = await lookup.LocationAsync(actualLocationId, "actualToLocationId", cancellationToken);
            if (actualLocation.IsBlocked)
            {
                throw new ValidationFailedException("actualToLocationId", $"Location {actualLocation.Code} is blocked.");
            }
            task.ChangeTarget(actualLocationId);
        }

        // The transfer is saved by the inventory service; the task is saved right after. A failed transfer leaves
        // the task open.
        if (task.FromLocationId != task.ToLocationId)
        {
            await inventoryService.TransferAsync(
                new TransferRequest(
                    task.MaterialId,
                    task.LotId,
                    task.FromLocationId,
                    task.ToLocationId,
                    task.Quantity,
                    null,
                    $"{task.Type} task {task.TaskNumber}",
                    task.SourceReference),
                cancellationToken);
        }
        task.Complete(guard.ActorName, clock.UtcNow, request.Notes);
        if (task.PickListId is { } pickListId)
        {
            await RefreshPickListAsync(pickListId, cancellationToken);
        }
        audit.Record(AuditAction.BusinessEvent, nameof(WarehouseTask), task.Id.ToString(), $"{task.Type} task {task.TaskNumber} completed");
        await db.SaveChangesAsync(cancellationToken);
        return (await ToTaskDtosAsync([task], cancellationToken)).Single();
    }

    public async Task<WarehouseTaskDto> CancelTaskAsync(Guid taskId, CancelTaskRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Wms.Manage, cancellationToken);
        var task = await LoadTaskAsync(taskId, cancellationToken);
        task.Cancel(request.Reason);
        if (task.PickListId is { } pickListId)
        {
            await RefreshPickListAsync(pickListId, cancellationToken);
        }
        audit.Record(AuditAction.BusinessEvent, nameof(WarehouseTask), task.Id.ToString(), $"{task.Type} task {task.TaskNumber} cancelled");
        await db.SaveChangesAsync(cancellationToken);
        return (await ToTaskDtosAsync([task], cancellationToken)).Single();
    }

    private async Task RefreshPickListAsync(Guid pickListId, CancellationToken cancellationToken)
    {
        var pickList = await db.PickLists.FirstOrDefaultAsync(existing => existing.Id == pickListId, cancellationToken);
        if (pickList is null)
        {
            return;
        }
        var tasks = await db.WarehouseTasks.Where(task => task.PickListId == pickListId).ToListAsync(cancellationToken);
        pickList.RefreshStatus(tasks);
    }

    private async Task<WarehouseTask> LoadTaskAsync(Guid taskId, CancellationToken cancellationToken)
    {
        return await db.WarehouseTasks.FirstOrDefaultAsync(existing => existing.Id == taskId, cancellationToken)
            ?? throw new NotFoundException(nameof(WarehouseTask), taskId);
    }

    // ---- picking ----------------------------------------------------------------------------------

    public async Task<PickListDto> CreateOrderPickListAsync(CreateOrderPickListRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Wms.Manage, cancellationToken);
        var materials = await orderMaterialService.GetAsync(request.ProductionOrderId, cancellationToken);

        var destinationLocationId = request.DestinationLocationId;
        if (destinationLocationId is null)
        {
            destinationLocationId = await (from location in db.StorageLocations.AsNoTracking()
                                           join warehouse in db.Warehouses.AsNoTracking() on location.WarehouseId equals warehouse.Id
                                           where warehouse.PlantId == materials.PlantId && location.Type == StorageLocationType.LineSide && !location.IsBlocked
                                           orderby location.Code
                                           select (Guid?)location.Id)
                .FirstOrDefaultAsync(cancellationToken);
            if (destinationLocationId is null)
            {
                throw new ValidationFailedException("destinationLocationId", "Choose a destination: the plant has no line-side location.");
            }
        }
        var destination = await lookup.LocationAsync(destinationLocationId.Value, "destinationLocationId", cancellationToken);
        if (destination.IsBlocked)
        {
            throw new ValidationFailedException("destinationLocationId", $"Location {destination.Code} is blocked.");
        }

        // What earlier pick lists of this order already cover.
        var coveredByEarlierPicks = await (from task in db.WarehouseTasks.AsNoTracking()
                                           join list in db.PickLists.AsNoTracking() on task.PickListId equals list.Id
                                           where list.ProductionOrderId == request.ProductionOrderId
                                                 && list.Status != PickListStatus.Cancelled
                                                 && task.Status != WarehouseTaskStatus.Cancelled
                                           select new { task.MaterialId, task.Quantity })
            .ToListAsync(cancellationToken);
        var coveredByMaterial = coveredByEarlierPicks
            .GroupBy(entry => entry.MaterialId)
            .ToDictionary(group => group.Key, group => group.Sum(entry => entry.Quantity));

        var reserved = await lookup.ReservedQuantitiesAsync(cancellationToken);
        var pickList = new PickList(lookup.NewNumber("PICK"), materials.PlantId, destination.Id, materials.OrderId, materials.OrderNumber);
        var newTasks = new List<WarehouseTask>();
        decimal totalShort = 0;

        foreach (var component in materials.Components.Where(component => component.OpenQuantityInBaseUnit > 0))
        {
            var alreadyCovered = coveredByMaterial.GetValueOrDefault(component.MaterialId);
            var demand = component.OpenQuantityInBaseUnit - alreadyCovered;
            if (demand <= 0)
            {
                continue;
            }
            var candidates = new List<PickCandidate>();
            foreach (var stockRow in component.UsableStock)
            {
                var isStoragePlace = stockRow.LocationType != StorageLocationType.LineSide && stockRow.StorageLocationId != destination.Id;
                if (!isStoragePlace || stockRow.LocationIsBlocked)
                {
                    continue;
                }
                var reservedHere = reserved.GetValueOrDefault((stockRow.MaterialId, stockRow.LotId, stockRow.StorageLocationId));
                var available = stockRow.Quantity - reservedHere;
                if (available > 0)
                {
                    candidates.Add(new PickCandidate(stockRow.BalanceId, stockRow.LotId, available, stockRow.ExpiresOn, stockRow.LastMovementAtUtc ?? DateTimeOffset.MinValue));
                }
            }
            var pickResult = StockPicking.FirstExpiryFirstOut(candidates, demand);
            foreach (var pick in pickResult.Picks)
            {
                var sourceRow = component.UsableStock.First(stockRow => stockRow.BalanceId == pick.BalanceId);
                var task = new WarehouseTask(
                    lookup.NewNumber("PT"),
                    WarehouseTaskType.Pick,
                    component.MaterialId,
                    pick.LotId,
                    pick.Quantity,
                    sourceRow.StorageLocationId,
                    destination.Id,
                    priority: 3,
                    sourceReference: materials.OrderNumber);
                task.LinkToPickList(pickList.Id);
                newTasks.Add(task);
                reserved[(component.MaterialId, pick.LotId, sourceRow.StorageLocationId)] =
                    reserved.GetValueOrDefault((component.MaterialId, pick.LotId, sourceRow.StorageLocationId)) + pick.Quantity;
            }
            totalShort += pickResult.ShortQuantity;
        }
        if (newTasks.Count == 0 && totalShort == 0)
        {
            throw new ConflictException($"Order {materials.OrderNumber} has nothing left to pick.");
        }
        if (newTasks.Count == 0)
        {
            throw new ConflictException($"No stock can be picked for order {materials.OrderNumber}: everything is missing or already promised to other tasks.");
        }

        pickList.RecordShortage(totalShort);
        db.PickLists.Add(pickList);
        db.WarehouseTasks.AddRange(newTasks);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(PickList),
            pickList.Id.ToString(),
            $"Pick list {pickList.PickListNumber} for order {materials.OrderNumber}: {newTasks.Count} tasks, short {totalShort:0.######}");
        await db.SaveChangesAsync(cancellationToken);
        return await GetPickListAsync(pickList.Id, cancellationToken);
    }

    public async Task<PagedResult<PickListDto>> ListPickListsAsync(PageRequest page, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Wms.Read, cancellationToken);
        var lists = db.PickLists.AsNoTracking();
        var total = await lists.CountAsync(cancellationToken);
        var pageOfLists = await lists.OrderByDescending(list => list.CreatedAtUtc).Skip(page.Skip).Take(page.SafePageSize).ToListAsync(cancellationToken);
        var dtos = await ToPickListDtosAsync(pageOfLists, cancellationToken);
        return new PagedResult<PickListDto>(dtos, total, page.SafePage, page.SafePageSize);
    }

    public async Task<PickListDto> GetPickListAsync(Guid pickListId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Wms.Read, cancellationToken);
        var pickList = await db.PickLists.AsNoTracking().FirstOrDefaultAsync(existing => existing.Id == pickListId, cancellationToken)
            ?? throw new NotFoundException(nameof(PickList), pickListId);
        return (await ToPickListDtosAsync([pickList], cancellationToken)).Single();
    }

    public async Task<PickListDto> CancelPickListAsync(Guid pickListId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Wms.Manage, cancellationToken);
        var pickList = await db.PickLists.FirstOrDefaultAsync(existing => existing.Id == pickListId, cancellationToken)
            ?? throw new NotFoundException(nameof(PickList), pickListId);
        pickList.Cancel();
        var openTasks = await db.WarehouseTasks
            .Where(task => task.PickListId == pickListId && (task.Status == WarehouseTaskStatus.Open || task.Status == WarehouseTaskStatus.InProgress))
            .ToListAsync(cancellationToken);
        foreach (var task in openTasks)
        {
            task.Cancel("Pick list cancelled");
        }
        audit.Record(AuditAction.BusinessEvent, nameof(PickList), pickList.Id.ToString(), $"Pick list {pickList.PickListNumber} cancelled");
        await db.SaveChangesAsync(cancellationToken);
        return await GetPickListAsync(pickListId, cancellationToken);
    }

    // ---- rules ------------------------------------------------------------------------------------

    public async Task<PutawayRuleDto> CreatePutawayRuleAsync(CreatePutawayRuleRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Wms.Manage, cancellationToken);
        await lookup.MaterialAsync(request.MaterialId, cancellationToken);
        await lookup.LocationAsync(request.StorageLocationId, "storageLocationId", cancellationToken);
        var rule = new PutawayRule(request.MaterialId, request.StorageLocationId, request.Priority);
        db.PutawayRules.Add(rule);
        await db.SaveChangesAsync(cancellationToken);
        return (await ListPutawayRulesAsync(cancellationToken)).First(listed => listed.Id == rule.Id);
    }

    public async Task<IReadOnlyList<PutawayRuleDto>> ListPutawayRulesAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Wms.Read, cancellationToken);
        var rules = await db.PutawayRules.AsNoTracking().OrderBy(rule => rule.Priority).ToListAsync(cancellationToken);
        var materials = await lookup.MaterialsAsync(rules.Select(rule => rule.MaterialId), cancellationToken);
        var locations = await lookup.LocationsAsync(rules.Select(rule => rule.StorageLocationId), cancellationToken);
        return rules
            .Select(rule => new PutawayRuleDto(
                rule.Id,
                rule.MaterialId,
                materials[rule.MaterialId].Code,
                materials[rule.MaterialId].Name,
                rule.StorageLocationId,
                locations.GetValueOrDefault(rule.StorageLocationId)?.Code ?? "?",
                rule.Priority,
                rule.IsActive))
            .OrderBy(rule => rule.MaterialCode)
            .ThenBy(rule => rule.Priority)
            .ToList();
    }

    public async Task DeactivatePutawayRuleAsync(Guid ruleId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Wms.Manage, cancellationToken);
        var rule = await db.PutawayRules.FirstOrDefaultAsync(existing => existing.Id == ruleId, cancellationToken)
            ?? throw new NotFoundException(nameof(PutawayRule), ruleId);
        rule.Deactivate();
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<ReplenishmentRuleDto> CreateReplenishmentRuleAsync(CreateReplenishmentRuleRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Wms.Manage, cancellationToken);
        await lookup.MaterialAsync(request.MaterialId, cancellationToken);
        var target = await lookup.LocationAsync(request.TargetLocationId, "targetLocationId", cancellationToken);
        var existing = await db.ReplenishmentRules.AnyAsync(
            rule => rule.MaterialId == request.MaterialId && rule.TargetLocationId == target.Id && rule.IsActive, cancellationToken);
        if (existing)
        {
            throw new ConflictException("There is already an active replenishment rule for this material and location.");
        }
        var created = new ReplenishmentRule(request.MaterialId, target.Id, request.MinimumQuantity, request.MaximumQuantity);
        db.ReplenishmentRules.Add(created);
        await db.SaveChangesAsync(cancellationToken);
        return (await ListReplenishmentRulesAsync(cancellationToken)).First(listed => listed.Id == created.Id);
    }

    public async Task<IReadOnlyList<ReplenishmentRuleDto>> ListReplenishmentRulesAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Wms.Read, cancellationToken);
        var rules = await db.ReplenishmentRules.AsNoTracking().ToListAsync(cancellationToken);
        var materials = await lookup.MaterialsAsync(rules.Select(rule => rule.MaterialId), cancellationToken);
        var locations = await lookup.LocationsAsync(rules.Select(rule => rule.TargetLocationId), cancellationToken);
        var result = new List<ReplenishmentRuleDto>();
        foreach (var rule in rules.OrderBy(rule => materials[rule.MaterialId].Code))
        {
            var onHand = await QuantityAtAsync(rule.MaterialId, rule.TargetLocationId, cancellationToken);
            var onTheWay = await QuantityOnTheWayAsync(rule.MaterialId, rule.TargetLocationId, cancellationToken);
            var material = materials[rule.MaterialId];
            result.Add(new ReplenishmentRuleDto(
                rule.Id,
                rule.MaterialId,
                material.Code,
                material.Name,
                rule.TargetLocationId,
                locations.GetValueOrDefault(rule.TargetLocationId)?.Code ?? "?",
                rule.MinimumQuantity,
                rule.MaximumQuantity,
                onHand,
                onTheWay,
                rule.IsActive && onHand + onTheWay <= rule.MinimumQuantity,
                rule.IsActive));
        }
        return result;
    }

    public async Task DeactivateReplenishmentRuleAsync(Guid ruleId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Wms.Manage, cancellationToken);
        var rule = await db.ReplenishmentRules.FirstOrDefaultAsync(existing => existing.Id == ruleId, cancellationToken)
            ?? throw new NotFoundException(nameof(ReplenishmentRule), ruleId);
        rule.Deactivate();
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Checks every active rule. Where the stock (including what is already on the way) has fallen to the minimum,
    /// tasks are created to fill the location up to the maximum, from other locations, earliest expiry first.
    /// </summary>
    public async Task<IReadOnlyList<ReplenishmentRunLineDto>> RunReplenishmentAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Wms.Manage, cancellationToken);
        var rules = await db.ReplenishmentRules.AsNoTracking().Where(rule => rule.IsActive).ToListAsync(cancellationToken);
        var materials = await lookup.MaterialsAsync(rules.Select(rule => rule.MaterialId), cancellationToken);
        var locations = await lookup.LocationsAsync(rules.Select(rule => rule.TargetLocationId), cancellationToken);
        var reserved = await lookup.ReservedQuantitiesAsync(cancellationToken);
        var results = new List<ReplenishmentRunLineDto>();

        foreach (var rule in rules)
        {
            var target = locations[rule.TargetLocationId];
            var onHand = await QuantityAtAsync(rule.MaterialId, rule.TargetLocationId, cancellationToken);
            var onTheWay = await QuantityOnTheWayAsync(rule.MaterialId, rule.TargetLocationId, cancellationToken);
            var needed = rule.QuantityNeeded(onHand + onTheWay);
            if (needed <= 0)
            {
                continue;
            }

            var sourceBalances = await db.StockBalances.AsNoTracking()
                .Where(balance => balance.MaterialId == rule.MaterialId
                                  && balance.PlantId == target.PlantId
                                  && balance.StorageLocationId != rule.TargetLocationId
                                  && balance.Quantity > 0)
                .ToListAsync(cancellationToken);
            var sourceLocations = await lookup.LocationsAsync(sourceBalances.Select(balance => balance.StorageLocationId), cancellationToken);
            var lotInfo = await db.MaterialLots.AsNoTracking()
                .Where(lot => lot.MaterialId == rule.MaterialId)
                .ToDictionaryAsync(lot => lot.Id, cancellationToken);
            var today = DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);

            var candidates = new List<PickCandidate>();
            foreach (var balance in sourceBalances)
            {
                var sourceLocation = sourceLocations[balance.StorageLocationId];
                if (sourceLocation.IsBlocked || sourceLocation.Type == StorageLocationType.LineSide || sourceLocation.Type == StorageLocationType.Staging)
                {
                    continue;
                }
                MaterialLot? lot = null;
                if (balance.LotId is { } lotId && !lotInfo.TryGetValue(lotId, out lot))
                {
                    continue;
                }
                if (lot is not null && !lot.IsUsable(today))
                {
                    continue;
                }
                var available = balance.Quantity - reserved.GetValueOrDefault((balance.MaterialId, balance.LotId, balance.StorageLocationId));
                if (available > 0)
                {
                    candidates.Add(new PickCandidate(balance.Id, balance.LotId, available, lot?.ExpiresOn, balance.LastMovementAtUtc ?? DateTimeOffset.MinValue));
                }
            }

            var pickResult = StockPicking.FirstExpiryFirstOut(candidates, needed);
            foreach (var pick in pickResult.Picks)
            {
                var balance = sourceBalances.First(candidate => candidate.Id == pick.BalanceId);
                db.WarehouseTasks.Add(new WarehouseTask(
                    lookup.NewNumber("REP"),
                    WarehouseTaskType.Replenishment,
                    rule.MaterialId,
                    pick.LotId,
                    pick.Quantity,
                    balance.StorageLocationId,
                    rule.TargetLocationId,
                    priority: 2,
                    sourceReference: $"Replenish {target.Code}"));
                reserved[(rule.MaterialId, pick.LotId, balance.StorageLocationId)] =
                    reserved.GetValueOrDefault((rule.MaterialId, pick.LotId, balance.StorageLocationId)) + pick.Quantity;
            }
            results.Add(new ReplenishmentRunLineDto(
                rule.Id,
                materials[rule.MaterialId].Code,
                target.Code,
                needed,
                needed - pickResult.ShortQuantity,
                pickResult.ShortQuantity,
                pickResult.Picks.Count));
        }

        if (results.Count > 0)
        {
            audit.Record(AuditAction.BusinessEvent, nameof(ReplenishmentRule), "run", $"Replenishment run: {results.Sum(line => line.TasksCreated)} tasks for {results.Count} rules");
            await db.SaveChangesAsync(cancellationToken);
        }
        return results;
    }

    private async Task<decimal> QuantityAtAsync(Guid materialId, Guid locationId, CancellationToken cancellationToken)
    {
        var quantities = await db.StockBalances.AsNoTracking()
            .Where(balance => balance.MaterialId == materialId && balance.StorageLocationId == locationId)
            .Select(balance => balance.Quantity)
            .ToListAsync(cancellationToken);
        return quantities.Sum();
    }

    private async Task<decimal> QuantityOnTheWayAsync(Guid materialId, Guid locationId, CancellationToken cancellationToken)
    {
        var quantities = await db.WarehouseTasks.AsNoTracking()
            .Where(task => task.MaterialId == materialId
                           && task.ToLocationId == locationId
                           && (task.Status == WarehouseTaskStatus.Open || task.Status == WarehouseTaskStatus.InProgress))
            .Select(task => task.Quantity)
            .ToListAsync(cancellationToken);
        return quantities.Sum();
    }

    // ---- overview ---------------------------------------------------------------------------------

    public async Task<WmsOverviewDto> OverviewAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Wms.Read, cancellationToken);
        var openDeliveries = await db.InboundDeliveries.AsNoTracking()
            .CountAsync(delivery => delivery.Status == InboundDeliveryStatus.Open || delivery.Status == InboundDeliveryStatus.PartiallyReceived, cancellationToken);
        var openTasks = await db.WarehouseTasks.AsNoTracking()
            .Where(task => task.Status == WarehouseTaskStatus.Open || task.Status == WarehouseTaskStatus.InProgress)
            .Select(task => task.Type)
            .ToListAsync(cancellationToken);
        var countsInProgress = await db.CountSessions.AsNoTracking()
            .CountAsync(session => session.Status == CountSessionStatus.Counting || session.Status == CountSessionStatus.Review, cancellationToken);
        var rulesBelowMinimum = (await ListReplenishmentRulesAsync(cancellationToken)).Count(rule => rule.IsBelowMinimum);
        return new WmsOverviewDto(
            openDeliveries,
            openTasks.Count(type => type == WarehouseTaskType.Putaway),
            openTasks.Count(type => type == WarehouseTaskType.Pick),
            openTasks.Count(type => type == WarehouseTaskType.Replenishment),
            countsInProgress,
            rulesBelowMinimum);
    }

    // ---- mapping ----------------------------------------------------------------------------------

    private async Task<List<DeliveryDto>> ToDeliveryDtosAsync(IReadOnlyList<InboundDelivery> deliveries, CancellationToken cancellationToken)
    {
        var deliveryIds = deliveries.Select(delivery => delivery.Id).ToList();
        var lines = await db.InboundDeliveryLines.AsNoTracking()
            .Where(line => deliveryIds.Contains(line.DeliveryId))
            .OrderBy(line => line.LineNumber)
            .ToListAsync(cancellationToken);
        var materials = await lookup.MaterialsAsync(lines.Select(line => line.MaterialId), cancellationToken);
        var locations = await lookup.LocationsAsync(deliveries.Select(delivery => delivery.ReceivingLocationId), cancellationToken);
        return deliveries
            .Select(delivery => new DeliveryDto(
                delivery.Id,
                delivery.DeliveryNumber,
                delivery.Status,
                delivery.SupplierName,
                delivery.ReferenceNumber,
                delivery.ExpectedOnUtc,
                delivery.ReceivingLocationId,
                locations.GetValueOrDefault(delivery.ReceivingLocationId)?.Code ?? "?",
                lines.Where(line => line.DeliveryId == delivery.Id)
                    .Select(line => new DeliveryLineDto(
                        line.Id,
                        line.LineNumber,
                        line.MaterialId,
                        materials[line.MaterialId].Code,
                        materials[line.MaterialId].Name,
                        line.ExpectedQuantity,
                        line.ReceivedQuantity,
                        line.OpenQuantity,
                        materials[line.MaterialId].UomCode))
                    .ToList()))
            .ToList();
    }

    private async Task<List<WarehouseTaskDto>> ToTaskDtosAsync(IReadOnlyList<WarehouseTask> tasks, CancellationToken cancellationToken)
    {
        var materials = await lookup.MaterialsAsync(tasks.Select(task => task.MaterialId), cancellationToken);
        var locations = await lookup.LocationsAsync(tasks.SelectMany(task => new[] { task.FromLocationId, task.ToLocationId }), cancellationToken);
        var lotNumbers = await lookup.LotNumbersAsync(tasks.Select(task => task.LotId), cancellationToken);
        return tasks
            .Select(task => new WarehouseTaskDto(
                task.Id,
                task.TaskNumber,
                task.Type,
                task.Status,
                task.MaterialId,
                materials[task.MaterialId].Code,
                materials[task.MaterialId].Name,
                task.LotId,
                task.LotId is { } lotId ? lotNumbers.GetValueOrDefault(lotId) : null,
                task.Quantity,
                materials[task.MaterialId].UomCode,
                task.FromLocationId,
                locations.GetValueOrDefault(task.FromLocationId)?.Code ?? "?",
                task.ToLocationId,
                locations.GetValueOrDefault(task.ToLocationId)?.Code ?? "?",
                task.Priority,
                task.SourceReference,
                task.AssignedTo,
                task.CreatedAtUtc,
                task.CompletedAtUtc,
                task.CompletedBy))
            .ToList();
    }

    private async Task<List<PickListDto>> ToPickListDtosAsync(IReadOnlyList<PickList> pickLists, CancellationToken cancellationToken)
    {
        var listIds = pickLists.Select(list => list.Id).ToList();
        var tasks = await db.WarehouseTasks.AsNoTracking()
            .Where(task => task.PickListId != null && listIds.Contains(task.PickListId.Value))
            .OrderBy(task => task.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        var taskDtos = await ToTaskDtosAsync(tasks, cancellationToken);
        var locations = await lookup.LocationsAsync(pickLists.Select(list => list.DestinationLocationId), cancellationToken);
        var result = new List<PickListDto>();
        foreach (var list in pickLists)
        {
            var listTasks = tasks.Where(task => task.PickListId == list.Id).Select(task => task.Id).ToHashSet();
            var listDtos = taskDtos.Where(dto => listTasks.Contains(dto.Id)).ToList();
            result.Add(new PickListDto(
                list.Id,
                list.PickListNumber,
                list.Status,
                list.OrderNumber,
                list.DestinationLocationId,
                locations.GetValueOrDefault(list.DestinationLocationId)?.Code ?? "?",
                list.ShortQuantity,
                listDtos.Count,
                listDtos.Count(dto => dto.Status is WarehouseTaskStatus.Open or WarehouseTaskStatus.InProgress),
                listDtos));
        }
        return result;
    }
}
