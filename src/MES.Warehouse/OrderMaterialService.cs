using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Engineering;
using MES.Domain.Inventory;
using MES.Domain.MasterData;
using MES.Domain.Organization;
using MES.Domain.Production;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Warehouse;

public interface IOrderMaterialService
{
    /// <summary>Requirement, consumption and stock availability of every component, and the received output.</summary>
    Task<OrderMaterialsDto> GetAsync(Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>Issues stock (a lot or serial numbers) to an order component and records the consumption on the order.</summary>
    Task<OrderMaterialsDto> IssueAsync(Guid orderId, IssueRequest request, CancellationToken cancellationToken = default);

    /// <summary>Gives issued material back to stock and reduces the consumption on the order.</summary>
    Task<OrderMaterialsDto> ReturnAsync(Guid orderId, ReturnRequest request, CancellationToken cancellationToken = default);

    /// <summary>Receives good output of the order into stock as a produced lot (and serial numbers).</summary>
    Task<OrderMaterialsDto> ReceiveOutputAsync(
        Guid orderId,
        OutputReceiptRequest request,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Material flow of production orders: availability check, issue of lots and serial numbers to components, returns
/// and receipt of the order's output as a produced lot. Each action changes stock, the genealogy and the order in
/// one save.
/// </summary>
internal sealed class OrderMaterialService(
    InventoryData data,
    StockLedger ledger,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock,
    IQualityInspectionRequests qualityInspectionRequests,
    IBusinessRuleGate businessRuleGate,
    ISerialNumberAllocator serialAllocator) : IOrderMaterialService
{
    private IApplicationDbContext Db => data.Db;

    public async Task<OrderMaterialsDto> GetAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Inventory.Read, cancellationToken);
        var order = await LoadOrderAsync(orderId, tracking: false, cancellationToken);
        return await MaterialsAsync(order, cancellationToken);
    }

    public async Task<OrderMaterialsDto> IssueAsync(
        Guid orderId,
        IssueRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Inventory.Move, cancellationToken);
        InputGuard.Positive(request.Quantity, "Quantity");
        var order = await LoadOrderAsync(orderId, tracking: true, cancellationToken);
        var component = ComponentOf(order, request.ComponentId);
        var material = await data.MaterialAsync(component.MaterialId, cancellationToken);
        var location = await data.LocationAsync(request.StorageLocationId, cancellationToken);
        if (location.PlantId != order.PlantId)
        {
            throw new ValidationFailedException(
                "storageLocationId",
                $"Storage location {location.Code} is not in the plant of order {order.Number}.");
        }
        var baseQuantity = await data.ConvertAsync(request.Quantity, component.UomId, material.BaseUomId, cancellationToken);
        var now = clock.UtcNow;

        // Business rules decide before anything is changed (a blocking rule refuses the issue).
        await businessRuleGate.EnforceAsync(
            new RuleSubject(
                RuleTriggerPoints.MaterialConsumption,
                order.PlantId,
                order.Id,
                null,
                null,
                null,
                material.Id,
                request.LotId,
                new Dictionary<string, object?> { ["issue.quantity"] = request.Quantity },
                "ProductionOrder",
                order.Number),
            cancellationToken);

        // The order records the consumption first: it refuses when the order is not executable.
        order.RecordConsumption(component.Id, request.Quantity, now, guard.ActorName);

        if (material.IsSerialControlled)
        {
            var serialUnitIds = (request.SerialUnitIds ?? []).Distinct().ToList();
            InventoryService.CheckSerialQuantity(material, baseQuantity, serialUnitIds.Count);
            var serialUnits = await Db.SerialUnits
                .Where(serialUnit => serialUnitIds.Contains(serialUnit.Id))
                .ToListAsync(cancellationToken);
            if (serialUnits.Count != serialUnitIds.Count)
            {
                throw new ValidationFailedException("serialUnitIds", "One or more serial numbers were not found.");
            }
            foreach (var serialUnit in serialUnits)
            {
                if (serialUnit.MaterialId != material.Id || serialUnit.StorageLocationId != location.Id)
                {
                    throw new ValidationFailedException(
                        "serialUnitIds",
                        $"Serial number {serialUnit.SerialNumber} is not {material.Code} in location {location.Code}.");
                }
                await EnsureLotIsUsableAsync(serialUnit.LotId, cancellationToken);
                serialUnit.IssueTo(order.Id, now);
                await IssueQuantityAsync(order, component, material, location.Id, serialUnit.LotId, serialUnit.Id, 1, cancellationToken);
            }
        }
        else if (request.LotId is { } lotId)
        {
            var lot = await LotOfMaterialAsync(material, lotId, cancellationToken);
            EnsureLotIsUsable(lot);
            await IssueQuantityAsync(order, component, material, location.Id, lot.Id, null, baseQuantity, cancellationToken);
        }
        else if (material.IsLotControlled)
        {
            // No lot chosen: take the lots in this location earliest expiry first.
            var candidates = await PickCandidatesAsync(material.Id, [location.Id], cancellationToken);
            var pickResult = StockPicking.FirstExpiryFirstOut(candidates, baseQuantity);
            if (!pickResult.IsComplete)
            {
                throw new ValidationFailedException(
                    "quantity",
                    $"Location {location.Code} has only {baseQuantity - pickResult.ShortQuantity:0.######} usable of {material.Code}.");
            }
            foreach (var pick in pickResult.Picks)
            {
                await IssueQuantityAsync(order, component, material, location.Id, pick.LotId, null, pick.Quantity, cancellationToken);
            }
        }
        else
        {
            await IssueQuantityAsync(order, component, material, location.Id, null, null, baseQuantity, cancellationToken);
        }

        audit.Record(
            AuditAction.BusinessEvent,
            nameof(ProductionOrder),
            order.Id.ToString(),
            $"Production order {order.Number}: {request.Quantity:0.######} of {material.Code} issued from {location.WarehouseCode}/{location.Code}");
        await Db.SaveChangesAsync(cancellationToken);
        return await MaterialsAsync(order, cancellationToken);
    }

    public async Task<OrderMaterialsDto> ReturnAsync(
        Guid orderId,
        ReturnRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Inventory.Move, cancellationToken);
        InputGuard.Positive(request.Quantity, "Quantity");
        var order = await LoadOrderAsync(orderId, tracking: true, cancellationToken);
        var component = ComponentOf(order, request.ComponentId);
        var material = await data.MaterialAsync(component.MaterialId, cancellationToken);
        var location = await data.LocationAsync(request.StorageLocationId, cancellationToken);
        if (location.PlantId != order.PlantId)
        {
            throw new ValidationFailedException(
                "storageLocationId",
                $"Storage location {location.Code} is not in the plant of order {order.Number}.");
        }
        if (request.Quantity > component.ConsumedQuantity)
        {
            throw new ValidationFailedException(
                "quantity",
                $"Only {component.ConsumedQuantity:0.######} of component {component.ItemNumber} is consumed.");
        }
        var baseQuantity = await data.ConvertAsync(request.Quantity, component.UomId, material.BaseUomId, cancellationToken);
        var now = clock.UtcNow;
        order.RecordConsumption(component.Id, -request.Quantity, now, guard.ActorName);

        if (material.IsSerialControlled)
        {
            var serialUnitIds = (request.SerialUnitIds ?? []).Distinct().ToList();
            InventoryService.CheckSerialQuantity(material, baseQuantity, serialUnitIds.Count);
            var serialUnits = await Db.SerialUnits
                .Where(serialUnit => serialUnitIds.Contains(serialUnit.Id))
                .ToListAsync(cancellationToken);
            if (serialUnits.Count != serialUnitIds.Count)
            {
                throw new ValidationFailedException("serialUnitIds", "One or more serial numbers were not found.");
            }
            foreach (var serialUnit in serialUnits)
            {
                serialUnit.ReturnFrom(order.Id, location.Id, now);
                await ReturnQuantityAsync(order, component, material, location.Id, serialUnit.LotId, serialUnit.Id, 1, request.Reason, cancellationToken);
            }
        }
        else
        {
            if (material.IsLotControlled && request.LotId is null)
            {
                throw new ValidationFailedException("lotId", $"Material {material.Code} is lot-controlled; choose the lot to return.");
            }
            if (request.LotId is { } lotId)
            {
                await LotOfMaterialAsync(material, lotId, cancellationToken);
            }
            await ReturnQuantityAsync(order, component, material, location.Id, request.LotId, null, baseQuantity, request.Reason, cancellationToken);
        }

        audit.Record(
            AuditAction.BusinessEvent,
            nameof(ProductionOrder),
            order.Id.ToString(),
            $"Production order {order.Number}: {request.Quantity:0.######} of {material.Code} returned to {location.WarehouseCode}/{location.Code}");
        await Db.SaveChangesAsync(cancellationToken);
        return await MaterialsAsync(order, cancellationToken);
    }

    public async Task<OrderMaterialsDto> ReceiveOutputAsync(
        Guid orderId,
        OutputReceiptRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Inventory.Move, cancellationToken);
        InputGuard.Positive(request.Quantity, "Quantity");
        var order = await LoadOrderAsync(orderId, tracking: false, cancellationToken);
        if (order.Status is OrderStatus.Created or OrderStatus.Cancelled or OrderStatus.Closed)
        {
            throw new ValidationFailedException("orderId", $"Order {order.Number} is {order.Status}; no output can be received.");
        }
        var materialId = await Db.Products
            .AsNoTracking()
            .Where(product => product.Id == order.ProductId)
            .Select(product => product.MaterialId)
            .FirstOrDefaultAsync(cancellationToken);
        if (materialId is null)
        {
            throw new ValidationFailedException(
                "orderId",
                "The product of this order has no inventory material. Set the material on the product first.");
        }
        var material = await data.MaterialAsync(materialId.Value, cancellationToken);
        var location = await data.LocationAsync(request.StorageLocationId, cancellationToken);
        if (location.PlantId != order.PlantId)
        {
            throw new ValidationFailedException(
                "storageLocationId",
                $"Storage location {location.Code} is not in the plant of order {order.Number}.");
        }
        var alreadyReceivedInOrderUnit = await ReceivedOutputInOrderUnitAsync(order, material, cancellationToken);
        var openToReceive = order.GoodQuantity - alreadyReceivedInOrderUnit;
        if (request.Quantity > openToReceive)
        {
            throw new ValidationFailedException(
                "quantity",
                $"Order {order.Number} has {order.GoodQuantity:0.######} good, of which {alreadyReceivedInOrderUnit:0.######} is already received; at most {Math.Max(0, openToReceive):0.######} more can be received.");
        }
        var baseQuantity = await data.ConvertAsync(request.Quantity, order.UomId, material.BaseUomId, cancellationToken);
        var serialNumbers = InventoryService.CleanSerialNumbers(request.SerialNumbers);
        if (material.IsSerialControlled && serialNumbers.Count == 0)
        {
            serialNumbers = await GeneratedSerialNumbersAsync(order, material, baseQuantity, cancellationToken);
        }
        InventoryService.CheckSerialQuantity(material, baseQuantity, serialNumbers.Count);

        var now = clock.UtcNow;
        var lot = await ProducedLotAsync(order, material, request, now, cancellationToken);
        lot.AddReceivedQuantity(baseQuantity);

        if (serialNumbers.Count == 0)
        {
            await ledger.PutAsync(
                new MovementData(
                    MovementType.ProductionReceipt,
                    material.Id,
                    lot.Id,
                    null,
                    null,
                    location.Id,
                    baseQuantity,
                    material.BaseUomId,
                    ProductionOrderId: order.Id,
                    Reference: order.Number),
                guard.ActorName,
                cancellationToken);
        }
        else
        {
            var existingSerialNumbers = await Db.SerialUnits
                .Where(serialUnit => serialUnit.MaterialId == material.Id && serialNumbers.Contains(serialUnit.SerialNumber))
                .Select(serialUnit => serialUnit.SerialNumber)
                .ToListAsync(cancellationToken);
            if (existingSerialNumbers.Count > 0)
            {
                throw new ValidationFailedException(
                    "serialNumbers",
                    $"Serial numbers already exist for {material.Code}: {string.Join(", ", existingSerialNumbers)}.");
            }
            foreach (var serialNumber in serialNumbers)
            {
                var serialUnit = new SerialUnit(serialNumber, material.Id, lot.Id, location.Id, order.Id, now);
                Db.SerialUnits.Add(serialUnit);
                await ledger.PutAsync(
                    new MovementData(
                        MovementType.ProductionReceipt,
                        material.Id,
                        lot.Id,
                        serialUnit.Id,
                        null,
                        location.Id,
                        1,
                        material.BaseUomId,
                        ProductionOrderId: order.Id,
                        Reference: order.Number),
                    guard.ActorName,
                    cancellationToken);
            }
        }
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(ProductionOrder),
            order.Id.ToString(),
            $"Production order {order.Number}: {request.Quantity:0.######} received into stock as lot {lot.LotNumber} at {location.WarehouseCode}/{location.Code}");
        // A produced lot received into quarantine gets a final inspection lot when an inspection plan applies.
        await qualityInspectionRequests.LotReceivedAsync(
            new LotReceipt(lot, baseQuantity, order.PlantId, null, order.Id, order.Number),
            cancellationToken);
        await Db.SaveChangesAsync(cancellationToken);
        return await MaterialsAsync(order, cancellationToken);
    }

    // ---- posting helpers ------------------------------------------------------------------------

    private async Task IssueQuantityAsync(
        ProductionOrder order,
        OrderComponent component,
        Material material,
        Guid storageLocationId,
        Guid? lotId,
        Guid? serialUnitId,
        decimal baseQuantity,
        CancellationToken cancellationToken)
    {
        await ledger.TakeAsync(
            new MovementData(
                MovementType.IssueToOrder,
                material.Id,
                lotId,
                serialUnitId,
                storageLocationId,
                null,
                baseQuantity,
                material.BaseUomId,
                ProductionOrderId: order.Id,
                OrderComponentId: component.Id,
                OperationNumber: component.OperationNumber,
                Reference: order.Number),
            guard.ActorName,
            cancellationToken);
        await ledger.LinkConsumptionAsync(
            order.Id,
            component.Id,
            material.Id,
            lotId,
            serialUnitId,
            material.BaseUomId,
            baseQuantity,
            cancellationToken);
    }

    private async Task ReturnQuantityAsync(
        ProductionOrder order,
        OrderComponent component,
        Material material,
        Guid storageLocationId,
        Guid? lotId,
        Guid? serialUnitId,
        decimal baseQuantity,
        string? reason,
        CancellationToken cancellationToken)
    {
        await ledger.LinkConsumptionAsync(
            order.Id,
            component.Id,
            material.Id,
            lotId,
            serialUnitId,
            material.BaseUomId,
            -baseQuantity,
            cancellationToken);
        await ledger.PutAsync(
            new MovementData(
                MovementType.ReturnFromOrder,
                material.Id,
                lotId,
                serialUnitId,
                null,
                storageLocationId,
                baseQuantity,
                material.BaseUomId,
                ProductionOrderId: order.Id,
                OrderComponentId: component.Id,
                OperationNumber: component.OperationNumber,
                Reason: reason,
                Reference: order.Number),
            guard.ActorName,
            cancellationToken);
    }

    /// <summary>The lot for an output receipt: the named (or batch-number) lot of this order, or a new one.</summary>
    private async Task<MaterialLot> ProducedLotAsync(
        ProductionOrder order,
        Material material,
        OutputReceiptRequest request,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        string lotNumber;
        if (!string.IsNullOrWhiteSpace(request.LotNumber))
        {
            lotNumber = MES.Domain.Common.Guard.Code(request.LotNumber, "Lot number");
        }
        else if (!string.IsNullOrWhiteSpace(order.BatchNumber))
        {
            lotNumber = order.BatchNumber;
        }
        else
        {
            lotNumber = order.Number;
        }
        var existingLot = await Db.MaterialLots.FirstOrDefaultAsync(
            lot => lot.MaterialId == material.Id && lot.LotNumber == lotNumber,
            cancellationToken);
        if (existingLot is not null)
        {
            if (existingLot.ProductionOrderId != order.Id)
            {
                throw new ValidationFailedException(
                    "lotNumber",
                    $"Lot {lotNumber} of {material.Code} already exists and was not made by order {order.Number}.");
            }
            return existingLot;
        }
        var manufacturedOn = DateOnly.FromDateTime(now.UtcDateTime);
        var expiresOn = request.ExpiresOn;
        if (expiresOn is null && material.ShelfLifeDays is { } shelfLifeDays)
        {
            expiresOn = manufacturedOn.AddDays(shelfLifeDays);
        }
        var newLot = MaterialLot.Produce(
            lotNumber,
            material.Id,
            order.Id,
            manufacturedOn,
            expiresOn,
            request.ReleaseOnReceipt,
            null,
            now,
            guard.ActorName);
        Db.MaterialLots.Add(newLot);
        return newLot;
    }

    /// <summary>Serial numbers from the serial scheme of the material (default ORDER-0001, ORDER-0002 ...).</summary>
    private async Task<List<string>> GeneratedSerialNumbersAsync(
        ProductionOrder order,
        Material material,
        decimal quantity,
        CancellationToken cancellationToken)
    {
        if (decimal.Truncate(quantity) != quantity)
        {
            throw new ValidationFailedException(
                "quantity",
                $"Material {material.Code} is serial-controlled; the quantity must be a whole number.");
        }
        var lineCode = order.ProductionLineId is { } lineId
            ? await Db.ProductionLines.AsNoTracking().Where(line => line.Id == lineId).Select(line => line.Code).FirstOrDefaultAsync(cancellationToken)
            : null;
        var plantCode = await Db.Plants.AsNoTracking().Where(plant => plant.Id == order.PlantId).Select(plant => plant.Code).FirstOrDefaultAsync(cancellationToken);
        var allocated = await serialAllocator.AllocateAsync(
            new SerialAllocationRequest(material.Id, material.Code, (int)quantity, order.Id, order.Number, lineCode, plantCode),
            cancellationToken);
        return allocated.ToList();
    }

    private async Task<decimal> ReceivedOutputInOrderUnitAsync(
        ProductionOrder order,
        Material material,
        CancellationToken cancellationToken)
    {
        var receivedInBaseUnit = await Db.MaterialLots
            .Where(lot => lot.ProductionOrderId == order.Id && lot.MaterialId == material.Id)
            .SumAsync(lot => lot.ReceivedQuantity, cancellationToken);
        if (receivedInBaseUnit == 0)
        {
            return 0;
        }
        return await data.ConvertAsync(receivedInBaseUnit, material.BaseUomId, order.UomId, cancellationToken);
    }

    private async Task<MaterialLot> LotOfMaterialAsync(Material material, Guid lotId, CancellationToken cancellationToken)
    {
        var lot = await Db.MaterialLots
            .AsNoTracking()
            .FirstOrDefaultAsync(existingLot => existingLot.Id == lotId, cancellationToken);
        if (lot is null || lot.MaterialId != material.Id)
        {
            throw new ValidationFailedException("lotId", $"The lot does not belong to material {material.Code}.");
        }
        return lot;
    }

    private void EnsureLotIsUsable(MaterialLot lot)
    {
        if (!lot.IsUsable(data.Today))
        {
            var detail = lot.Status == LotStatus.Released ? $"expired on {lot.ExpiresOn:yyyy-MM-dd}" : lot.Status.ToString();
            throw new ValidationFailedException("lotId", $"Lot {lot.LotNumber} is {detail} and cannot be issued.");
        }
    }

    private async Task EnsureLotIsUsableAsync(Guid? lotId, CancellationToken cancellationToken)
    {
        if (lotId is null)
        {
            return;
        }
        var lot = await Db.MaterialLots.AsNoTracking().FirstAsync(existingLot => existingLot.Id == lotId, cancellationToken);
        EnsureLotIsUsable(lot);
    }

    /// <summary>Usable stock of a material in the given locations, for picking earliest expiry first.</summary>
    internal async Task<List<PickCandidate>> PickCandidatesAsync(
        Guid materialId,
        IReadOnlyCollection<Guid> storageLocationIds,
        CancellationToken cancellationToken)
    {
        var today = data.Today;
        var rows = await (from balance in Db.StockBalances
                          join lotJoin in Db.MaterialLots on balance.LotId equals lotJoin.Id into lots
                          from lot in lots.DefaultIfEmpty()
                          where balance.MaterialId == materialId
                              && storageLocationIds.Contains(balance.StorageLocationId)
                              && balance.Quantity > 0
                          select new
                          {
                              balance.Id,
                              balance.LotId,
                              balance.Quantity,
                              LotStatus = lot == null ? (LotStatus?)null : lot.Status,
                              ExpiresOn = lot == null ? null : lot.ExpiresOn,
                              FirstReceivedAtUtc = lot == null ? (DateTimeOffset?)null : lot.CreatedFirstAtUtc,
                          })
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        var candidates = new List<PickCandidate>();
        foreach (var row in rows)
        {
            var isUsable = row.LotId is null
                || (row.LotStatus == LotStatus.Released && (row.ExpiresOn is null || row.ExpiresOn >= today));
            if (!isUsable)
            {
                continue;
            }
            candidates.Add(new PickCandidate(
                row.Id,
                row.LotId,
                row.Quantity,
                row.ExpiresOn,
                row.FirstReceivedAtUtc ?? DateTimeOffset.MinValue));
        }
        return candidates;
    }

    // ---- reading --------------------------------------------------------------------------------

    private async Task<ProductionOrder> LoadOrderAsync(Guid orderId, bool tracking, CancellationToken cancellationToken)
    {
        var orders = tracking ? Db.ProductionOrders : Db.ProductionOrders.AsNoTracking();
        return await orders
            .Include(order => order.Components)
            .Include(order => order.Events)
            .AsSplitQuery()
            .FirstOrDefaultAsync(order => order.Id == orderId, cancellationToken)
            ?? throw new NotFoundException("Production order", orderId);
    }

    private static OrderComponent ComponentOf(ProductionOrder order, Guid componentId)
    {
        var component = order.Components.FirstOrDefault(orderComponent => orderComponent.Id == componentId);
        if (component is null)
        {
            throw new ValidationFailedException("componentId", "Component not found on this order.");
        }
        if (component.Category != BomItemCategory.Stock)
        {
            throw new ValidationFailedException(
                "componentId",
                $"Component {component.ItemNumber} is a {component.Category} item and is not issued from stock.");
        }
        return component;
    }

    private async Task<OrderMaterialsDto> MaterialsAsync(ProductionOrder order, CancellationToken cancellationToken)
    {
        var plantCode = await Db.Plants
            .AsNoTracking()
            .Where(plant => plant.Id == order.PlantId)
            .Select(plant => plant.Code)
            .FirstAsync(cancellationToken);
        var backflushMode = await data.BackflushModeAsync(order.PlantId, cancellationToken);
        var uomCodes = await data.UomCodesAsync(cancellationToken);
        var materialIds = order.Components.Select(component => component.MaterialId).Distinct().ToList();
        var materials = await Db.Materials
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(material => materialIds.Contains(material.Id))
            .ToDictionaryAsync(material => material.Id, cancellationToken);
        var stockRows = await data.StockRowsAsync(
            Db.StockBalances
                .AsNoTracking()
                .Where(balance => balance.PlantId == order.PlantId
                    && materialIds.Contains(balance.MaterialId)
                    && balance.Quantity > 0),
            cancellationToken);
        var usableStockRows = stockRows.Where(row => row.IsUsable).ToList();
        var links = await Db.GenealogyLinks
            .AsNoTracking()
            .Where(link => link.ProductionOrderId == order.Id && link.Quantity > 0)
            .ToListAsync(cancellationToken);
        var linkedLotIds = links.Where(link => link.LotId is not null).Select(link => link.LotId!.Value).Distinct().ToList();
        var linkedSerialIds = links
            .Where(link => link.SerialUnitId is not null)
            .Select(link => link.SerialUnitId!.Value)
            .Distinct()
            .ToList();
        var lotNumbers = await Db.MaterialLots
            .AsNoTracking()
            .Where(lot => linkedLotIds.Contains(lot.Id))
            .ToDictionaryAsync(lot => lot.Id, lot => lot.LotNumber, cancellationToken);
        var serialNumbers = await Db.SerialUnits
            .AsNoTracking()
            .Where(serialUnit => linkedSerialIds.Contains(serialUnit.Id))
            .ToDictionaryAsync(serialUnit => serialUnit.Id, serialUnit => serialUnit.SerialNumber, cancellationToken);

        var componentRows = new List<ComponentMaterialDto>();
        var everythingAvailable = true;
        foreach (var component in order.Components.OrderBy(orderComponent => orderComponent.ItemNumber))
        {
            var material = materials[component.MaterialId];
            var openInBaseUnit = component.OpenQuantity;
            if (component.OpenQuantity > 0 && component.UomId != material.BaseUomId)
            {
                var converter = await data.ConverterAsync(cancellationToken);
                var factor = converter.FindFactor(component.UomId, material.BaseUomId);
                openInBaseUnit = factor is null ? component.OpenQuantity : Math.Round(component.OpenQuantity * factor.Value, 6);
            }
            var usableRowsOfMaterial = usableStockRows.Where(row => row.MaterialId == material.Id).ToList();
            var usableInPlant = usableRowsOfMaterial.Sum(row => row.Quantity);
            var usableLineSide = usableRowsOfMaterial
                .Where(row => row.LocationType == StorageLocationType.LineSide)
                .Sum(row => row.Quantity);
            var isStockItem = component.Category == BomItemCategory.Stock;
            var shortQuantity = isStockItem ? Math.Max(0, openInBaseUnit - usableInPlant) : 0;
            if (shortQuantity > 0)
            {
                everythingAvailable = false;
            }
            var consumedItems = links
                .Where(link => link.OrderComponentId == component.Id)
                .Select(link => new ConsumedItemDto(
                    link.LotId,
                    link.LotId is { } lotId ? lotNumbers.GetValueOrDefault(lotId) : null,
                    link.SerialUnitId,
                    link.SerialUnitId is { } serialUnitId ? serialNumbers.GetValueOrDefault(serialUnitId) : null,
                    link.Quantity,
                    uomCodes.GetValueOrDefault(link.UomId, "?")))
                .ToList();
            componentRows.Add(new ComponentMaterialDto(
                component.Id,
                component.ItemNumber,
                component.OperationNumber,
                material.Id,
                material.Code,
                material.Name,
                material.IsLotControlled,
                material.IsSerialControlled,
                component.IsBackflushed,
                component.IsCritical,
                component.RequiredQuantity,
                component.ConsumedQuantity,
                component.OpenQuantity,
                uomCodes.GetValueOrDefault(component.UomId, "?"),
                openInBaseUnit,
                uomCodes.GetValueOrDefault(material.BaseUomId, "?"),
                usableInPlant,
                usableLineSide,
                shortQuantity,
                usableRowsOfMaterial,
                consumedItems));
        }

        var output = await OutputAsync(order, uomCodes, cancellationToken);
        return new OrderMaterialsDto(
            order.Id,
            order.Number,
            order.Status,
            order.PlantId,
            plantCode,
            backflushMode,
            everythingAvailable,
            componentRows,
            output);
    }

    private async Task<OrderOutputDto> OutputAsync(
        ProductionOrder order,
        Dictionary<Guid, string> uomCodes,
        CancellationToken cancellationToken)
    {
        var materialId = await Db.Products
            .AsNoTracking()
            .Where(product => product.Id == order.ProductId)
            .Select(product => product.MaterialId)
            .FirstOrDefaultAsync(cancellationToken);
        var orderUomCode = uomCodes.GetValueOrDefault(order.UomId, "?");
        if (materialId is null)
        {
            return new OrderOutputDto(null, null, false, orderUomCode, order.GoodQuantity, 0, 0, []);
        }
        var material = await Db.Materials
            .AsNoTracking()
            .IgnoreQueryFilters()
            .FirstAsync(existingMaterial => existingMaterial.Id == materialId, cancellationToken);
        var producedLots = await Db.MaterialLots
            .AsNoTracking()
            .Where(lot => lot.ProductionOrderId == order.Id)
            .OrderBy(lot => lot.CreatedFirstAtUtc)
            .ToListAsync(cancellationToken);
        var producedLotIds = producedLots.Select(lot => lot.Id).ToList();
        var serialCounts = await Db.SerialUnits
            .AsNoTracking()
            .Where(serialUnit => serialUnit.LotId != null && producedLotIds.Contains(serialUnit.LotId.Value))
            .GroupBy(serialUnit => serialUnit.LotId!.Value)
            .Select(group => new { LotId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.LotId, row => row.Count, cancellationToken);
        var receivedInOrderUnit = 0m;
        var receivedInBaseUnit = producedLots
            .Where(lot => lot.MaterialId == material.Id)
            .Sum(lot => lot.ReceivedQuantity);
        if (receivedInBaseUnit > 0)
        {
            var converter = await data.ConverterAsync(cancellationToken);
            var factor = converter.FindFactor(material.BaseUomId, order.UomId);
            receivedInOrderUnit = factor is null ? receivedInBaseUnit : Math.Round(receivedInBaseUnit * factor.Value, 6);
        }
        var lotRows = producedLots
            .Select(lot => new ProducedLotDto(
                lot.Id,
                lot.LotNumber,
                lot.Status,
                lot.ReceivedQuantity,
                serialCounts.GetValueOrDefault(lot.Id)))
            .ToList();
        return new OrderOutputDto(
            material.Id,
            material.Code,
            material.IsSerialControlled,
            orderUomCode,
            order.GoodQuantity,
            receivedInOrderUnit,
            Math.Max(0, order.GoodQuantity - receivedInOrderUnit),
            lotRows);
    }
}
