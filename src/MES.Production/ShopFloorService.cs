using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Common;
using MES.Domain.Production;
using MES.Domain.ReasonCodes;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Production;

public interface IShopFloorService
{
    Task<IReadOnlyList<WorkCenterOptionDto>> WorkCentersAsync(
        Guid? plantId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OperatorOptionDto>> OperatorsAsync(Guid? plantId, CancellationToken cancellationToken = default);
    /// <summary>The operator record linked to the signed-in user, if any.</summary>
    Task<OperatorOptionDto?> CurrentOperatorAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DispatchItemDto>> DispatchListAsync(
        Guid workCenterId,
        bool includePending,
        CancellationToken cancellationToken = default);

    Task<DispatchItemDto> GetOperationAsync(Guid operationId, CancellationToken cancellationToken = default);

    Task<DispatchItemDto> DispatchAsync(
        Guid operationId,
        DispatchRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DispatchItemDto>> ResequenceAsync(
        Guid workCenterId,
        ResequenceRequest request,
        CancellationToken cancellationToken = default);

    Task<DispatchItemDto> StartAsync(
        Guid operationId,
        StartRequest request,
        CancellationToken cancellationToken = default);

    Task<DispatchItemDto> PauseAsync(Guid operationId, string? reason, CancellationToken cancellationToken = default, string? reasonCode = null);
    Task<DispatchItemDto> ResumeAsync(Guid operationId, CancellationToken cancellationToken = default);

    Task<DispatchItemDto> ConfirmAsync(
        Guid operationId,
        ConfirmRequest request,
        CancellationToken cancellationToken = default);

    Task<DispatchItemDto> CompleteOperationAsync(Guid operationId, CancellationToken cancellationToken = default);

    Task<OrderDto> ReverseConfirmationAsync(
        Guid orderId,
        Guid confirmationId,
        string? reason,
        CancellationToken cancellationToken = default);

    Task<OrderDto> RecordConsumptionAsync(
        Guid orderId,
        Guid componentId,
        decimal quantity,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Shop-floor execution: dispatch lists per work center, machine and operator allocation, sequencing, and the
/// operator actions (start, pause, resume, report good / scrap / rework, complete), confirmation reversal and
/// manual component consumption.
/// </summary>
internal sealed class ShopFloorService(
    ProductionData data,
    ProductionMapper mapper,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock,
    ICurrentUser user,
    IOrderMaterialPosting materialPosting,
    IOperationQualityGate qualityGate,
    IUnitBookingGate unitBookingGate,
    IEnumerable<IOperationReadinessCheck> readinessChecks,
    IEnumerable<IOperationUsageRecorder> usageRecorders,
    IBusinessRuleGate businessRuleGate,
    IOutboundEventPublisher outboundEvents,
    IReasonCodeRecorder reasonCodeRecorder) : IShopFloorService
{
    private IApplicationDbContext Db => data.Db;

    private static readonly OrderStatus[] ExecutableStatuses = [
        OrderStatus.Released,
        OrderStatus.InProgress,
        OrderStatus.OnHold];

    public async Task<IReadOnlyList<WorkCenterOptionDto>> WorkCentersAsync(
        Guid? plantId,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Read, cancellationToken);
        var workCenters = await data.WorkCentersAsync(plantId, cancellationToken);
        var ids = workCenters.Select(workCenter => workCenter.Id).ToList();
        var units = await data.CapacityUnitsAsync(ids, cancellationToken);
        var plants = await Db.Plants
            .AsNoTracking()
            .ToDictionaryAsync(plant => plant.Id, plant => plant.Code, cancellationToken);
        var machines = await Db.Machines
            .AsNoTracking()
            .Where(machine => machine.IsActive && ids.Contains(machine.WorkCenterId))
            .OrderBy(machine => machine.Code)
            .Select(machine => new { machine.WorkCenterId, machine.Id, machine.Code, machine.Name })
            .ToListAsync(cancellationToken);
        return workCenters
            .Select(workCenter => new WorkCenterOptionDto(
                workCenter.Id,
                workCenter.Code,
                workCenter.Name,
                workCenter.PlantId,
                plants.GetValueOrDefault(workCenter.PlantId, "?"),
                workCenter.LineCode,
                units[workCenter.Id],
                machines
                    .Where(machine => machine.WorkCenterId == workCenter.Id)
                    .Select(machine => new LookupItem(machine.Id, machine.Code, machine.Name))
                    .ToList()))
            .ToList();
    }

    public async Task<IReadOnlyList<OperatorOptionDto>> OperatorsAsync(
        Guid? plantId,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Read, cancellationToken);
        return await Db.Operators
            .AsNoTracking()
            .Where(@operator => @operator.IsActive
                && (plantId == null || @operator.PlantId == null || @operator.PlantId == plantId))
            .OrderBy(@operator => @operator.LastName)
            .ThenBy(@operator => @operator.FirstName)
            .Select(@operator => new OperatorOptionDto(
                @operator.Id,
                @operator.EmployeeNumber,
                @operator.FirstName + " " + @operator.LastName,
                @operator.PlantId))
            .ToListAsync(cancellationToken);
    }

    public async Task<OperatorOptionDto?> CurrentOperatorAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Read, cancellationToken);
        if (user.UserId is not { } userId)
        {
            return null;
        }
        return await Db.Operators
            .AsNoTracking()
            .Where(@operator => @operator.IsActive && @operator.UserId == userId)
            .Select(@operator => new OperatorOptionDto(
                @operator.Id,
                @operator.EmployeeNumber,
                @operator.FirstName + " " + @operator.LastName,
                @operator.PlantId))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DispatchItemDto>> DispatchListAsync(
        Guid workCenterId,
        bool includePending,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Read, cancellationToken);
        var wanted = includePending
            ? new[] { OperationStatus.Pending, OperationStatus.Ready, OperationStatus.Running, OperationStatus.Paused }
            : new[] { OperationStatus.Ready, OperationStatus.Running, OperationStatus.Paused };
        var orders = await data.OrdersWithOperations()
            .Where(productionOrder => ExecutableStatuses.Contains(productionOrder.Status)
                && productionOrder.Operations.Any(orderOperation => orderOperation.WorkCenterId == workCenterId
                    && wanted.Contains(orderOperation.Status)))
            .ToListAsync(cancellationToken);
        var rows = orders.SelectMany(productionOrder => productionOrder.Operations
            .Where(orderOperation => orderOperation.WorkCenterId == workCenterId
                && wanted.Contains(orderOperation.Status))
            .Select(orderOperation => (productionOrder, orderOperation)));
        var items = await mapper.DispatchItemsAsync(rows, clock.UtcNow, cancellationToken);
        return Order(items).ToList();
    }

    /// <summary>Running first, then paused, then the queue: dispatch position, scheduled start, priority, due date.</summary>
    internal static IEnumerable<DispatchItemDto> Order(IEnumerable<DispatchItemDto> items)
    {
        return items
            .OrderBy(
                dispatchItemDto =>
                    dispatchItemDto.Status switch { OperationStatus.Running => 0, OperationStatus.Paused => 1, OperationStatus.Ready => 2, _ => 3 })
            .ThenBy(dispatchItemDto => dispatchItemDto.DispatchSequence ?? int.MaxValue)
            .ThenBy(dispatchItemDto => dispatchItemDto.ScheduledStart ?? DateTimeOffset.MaxValue)
            .ThenBy(dispatchItemDto => dispatchItemDto.Priority)
            .ThenBy(dispatchItemDto => dispatchItemDto.DueDate ?? DateTimeOffset.MaxValue)
            .ThenBy(dispatchItemDto => dispatchItemDto.OrderNumber, StringComparer.Ordinal)
            .ThenBy(dispatchItemDto => dispatchItemDto.OperationNumber);
    }

    public async Task<DispatchItemDto> GetOperationAsync(
        Guid operationId,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Read, cancellationToken);
        var order = await data.LoadAsync(
            await data.OrderIdOfOperationAsync(operationId, cancellationToken),
            cancellationToken,
            tracking: false);
        return await ItemAsync(order, operationId, cancellationToken);
    }

    public async Task<DispatchItemDto> DispatchAsync(
        Guid operationId,
        DispatchRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Plan, cancellationToken);
        var order = await LoadByOperationAsync(operationId, cancellationToken);
        var operation = order.GetOperation(operationId);
        await ValidateAllocationAsync(order, operation, request.MachineId, request.OperatorId, cancellationToken);
        order.Dispatch(
            operationId,
            request.MachineId,
            request.OperatorId,
            request.Sequence,
            clock.UtcNow,
            guard.ActorName);
        return await SaveAsync(
            order,
            operationId,
            $"operation {operation.OperationNumber} dispatched",
            cancellationToken);
    }

    public async Task<IReadOnlyList<DispatchItemDto>> ResequenceAsync(
        Guid workCenterId,
        ResequenceRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Plan, cancellationToken);
        var ids = request.OperationIds.Distinct().ToList();
        var orders = await data
            .OrdersWithDetails(tracking: true)
            .Where(productionOrder => productionOrder.Operations.Any(orderOperation => ids.Contains(orderOperation.Id)))
            .ToListAsync(cancellationToken);
        var now = clock.UtcNow;
        for (var index = 0; index < ids.Count; index++)
        {
            var order = orders.FirstOrDefault(
                productionOrder => productionOrder.Operations.Any(orderOperation => orderOperation.Id == ids[index]))
                ?? throw new NotFoundException("Operation", ids[index]);
            var operation = order.GetOperation(ids[index]);
            if (operation.WorkCenterId != workCenterId)
            {
                throw new ValidationFailedException(
                    nameof(request.OperationIds),
                    $"Operation {operation.OperationNumber} of order {order.Number} belongs to another work center.");
            }
            order.Dispatch(
                operation.Id,
                operation.AssignedMachineId,
                operation.AssignedOperatorId,
                (index + 1) * 10,
                now,
                guard.ActorName);
        }
        audit.Record(
            AuditAction.BusinessEvent,
            "WorkCenter",
            workCenterId.ToString(),
            $"Dispatch sequence changed for {ids.Count} operations");
        await Db.SaveChangesAsync(cancellationToken);
        return await DispatchListAsync(workCenterId, true, cancellationToken);
    }

    public async Task<DispatchItemDto> StartAsync(
        Guid operationId,
        StartRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Execute, cancellationToken);
        var order = await LoadByOperationAsync(operationId, cancellationToken);
        var operation = order.GetOperation(operationId);
        await ValidateAllocationAsync(order, operation, request.MachineId, request.OperatorId, cancellationToken);
        var resources = ResourcesOf(order, operation, request.MachineId, request.OperatorId);
        // Machine equipment, tools and the operator's qualification must allow the work.
        await EnsureResourcesReadyAsync(resources, cancellationToken);
        await EnforceBusinessRulesAsync(
            RuleTriggerPoints.OperationStart,
            order,
            operation,
            request.MachineId,
            request.OperatorId,
            null,
            cancellationToken);
        order.StartOperation(operationId, request.MachineId, request.OperatorId, clock.UtcNow, guard.ActorName);
        return await SaveAsync(order, operationId, null, cancellationToken);
    }

    public async Task<DispatchItemDto> PauseAsync(
        Guid operationId,
        string? reason,
        CancellationToken cancellationToken = default,
        string? reasonCode = null)
    {
        await guard.DemandAsync(Permissions.Production.Execute, cancellationToken);
        var order = await LoadByOperationAsync(operationId, cancellationToken);
        var resolution = await reasonCodeRecorder.RecordAsync(
            new ReasonCapture(
                ReasonContext.OperationPause,
                reasonCode,
                reason,
                new ReasonEventFacts(
                    PlantId: order.PlantId,
                    ProductionOrderId: order.Id,
                    OrderOperationId: operationId,
                    MachineId: order.GetOperation(operationId).AssignedMachineId,
                    SourceType: nameof(OrderOperation),
                    SourceId: operationId)),
            cancellationToken);
        order.PauseOperation(operationId, resolution.Text, clock.UtcNow, guard.ActorName);
        return await SaveAsync(order, operationId, null, cancellationToken);
    }

    public async Task<DispatchItemDto> ResumeAsync(Guid operationId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Execute, cancellationToken);
        var order = await LoadByOperationAsync(operationId, cancellationToken);
        order.ResumeOperation(operationId, clock.UtcNow, guard.ActorName);
        return await SaveAsync(order, operationId, null, cancellationToken);
    }

    public async Task<DispatchItemDto> ConfirmAsync(
        Guid operationId,
        ConfirmRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Execute, cancellationToken);
        var order = await LoadByOperationAsync(operationId, cancellationToken);
        var operation = order.GetOperation(operationId);
        await ValidateAllocationAsync(order, operation, request.MachineId, request.OperatorId, cancellationToken);
        if (request.IsFinal)
        {
            // Blocking quality checkpoints must have passed before the operation can be finished.
            await qualityGate.EnsureOperationCanFinishAsync(order, operation, cancellationToken);
        }
        if (request.GoodQuantity > 0)
        {
            // A unit with an open defect cannot be booked good until the defect is repaired, scrapped or accepted.
            if (request.SerialNumber is not null && request.GoodQuantity != 1)
            {
                throw new ValidationFailedException(nameof(request.GoodQuantity), "A booking with a serial number is for exactly one unit.");
            }
            await unitBookingGate.EnsureCanBookAsync(
                new UnitBookingCheck(order.Id, order.Number, order.Quantity, order.GoodQuantity, request.GoodQuantity, request.SerialNumber),
                cancellationToken);
        }
        var resources = ResourcesOf(order, operation, request.MachineId, request.OperatorId) with { IsStart = false };
        // The operator who reports must be qualified; equipment and tools were checked at the start.
        await EnsureResourcesReadyAsync(resources, cancellationToken);
        var reportFacts = new Dictionary<string, object?>
        {
            ["report.good"] = request.GoodQuantity,
            ["report.scrap"] = request.ScrapQuantity,
            ["report.rework"] = request.ReworkQuantity,
            ["report.isFinal"] = request.IsFinal
        };
        await EnforceBusinessRulesAsync(
            RuleTriggerPoints.ProductionReport,
            order,
            operation,
            request.MachineId,
            request.OperatorId,
            reportFacts,
            cancellationToken);
        if (request.IsFinal)
        {
            await EnforceBusinessRulesAsync(
                RuleTriggerPoints.OperationComplete,
                order,
                operation,
                request.MachineId,
                request.OperatorId,
                reportFacts,
                cancellationToken);
        }
        var consumptionBefore = BackflushedConsumption(order);
        var machineId = request.MachineId ?? operation.AssignedMachineId;
        var scrapResolution = new ReasonResolution(null, request.ScrapReason, null);
        if (request.ScrapQuantity > 0)
        {
            scrapResolution = await reasonCodeRecorder.RecordAsync(
                new ReasonCapture(
                    ReasonContext.ScrapReport,
                    request.ScrapReasonCode,
                    request.ScrapReason,
                    new ReasonEventFacts(
                        Quantity: request.ScrapQuantity,
                        PlantId: order.PlantId,
                        ProductionOrderId: order.Id,
                        OrderOperationId: operationId,
                        MachineId: machineId,
                        SourceType: nameof(ProductionConfirmation))),
                cancellationToken);
        }
        var reworkResolution = new ReasonResolution(null, null, null);
        if (request.ReworkQuantity > 0)
        {
            reworkResolution = await reasonCodeRecorder.RecordAsync(
                new ReasonCapture(
                    ReasonContext.ReworkReport,
                    request.ReworkReasonCode,
                    request.Comment,
                    new ReasonEventFacts(
                        Quantity: request.ReworkQuantity,
                        PlantId: order.PlantId,
                        ProductionOrderId: order.Id,
                        OrderOperationId: operationId,
                        MachineId: machineId,
                        SourceType: nameof(ProductionConfirmation))),
                cancellationToken);
        }
        order.Confirm(
            operationId,
            new ConfirmationData(
                request.GoodQuantity,
                request.ScrapQuantity,
                request.ReworkQuantity,
                scrapResolution.Text,
                request.OperatorId,
                request.MachineId,
                request.LaborMinutes,
                request.IsFinal,
                request.Comment,
                scrapResolution.ReasonCodeId,
                reworkResolution.ReasonCodeId),
            clock.UtcNow,
            guard.ActorName);
        await PostBackflushedStockAsync(order, operation.OperationNumber, consumptionBefore, cancellationToken);
        await outboundEvents.ConfirmationReportedAsync(order, order.Confirmations.Last(), cancellationToken);
        var reportedQuantity = request.GoodQuantity + request.ScrapQuantity + request.ReworkQuantity;
        if (reportedQuantity > 0)
        {
            foreach (var usageRecorder in usageRecorders)
            {
                await usageRecorder.ProductionReportedAsync(resources, reportedQuantity, cancellationToken);
            }
        }
        return await SaveAsync(
            order,
            operationId,
            $"operation {operation.OperationNumber}: {request.GoodQuantity:0.###} good, {request.ScrapQuantity:0.###} scrap, {request.ReworkQuantity:0.###} rework reported" + (request.IsFinal
                ? " (final)"
                : ""),
            cancellationToken);
    }

    public async Task<DispatchItemDto> CompleteOperationAsync(
        Guid operationId,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Execute, cancellationToken);
        var order = await LoadByOperationAsync(operationId, cancellationToken);
        var operation = order.GetOperation(operationId);
        await qualityGate.EnsureOperationCanFinishAsync(order, operation, cancellationToken);
        await EnforceBusinessRulesAsync(
            RuleTriggerPoints.OperationComplete,
            order,
            operation,
            operation.AssignedMachineId,
            operation.AssignedOperatorId,
            null,
            cancellationToken);
        order.CompleteOperation(operationId, clock.UtcNow, guard.ActorName);
        return await SaveAsync(
            order,
            operationId,
            $"operation {operation.OperationNumber} completed",
            cancellationToken);
    }

    public async Task<OrderDto> ReverseConfirmationAsync(
        Guid orderId,
        Guid confirmationId,
        string? reason,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Supervise, cancellationToken);
        var order = await data.LoadAsync(orderId, cancellationToken);
        var consumptionBefore = BackflushedConsumption(order);
        var reversal = order.Reverse(confirmationId, reason ?? "", clock.UtcNow, guard.ActorName);
        await PostBackflushedStockAsync(order, reversal.OperationNumber, consumptionBefore, cancellationToken);
        audit.Record(AuditAction.BusinessEvent, nameof(ProductionOrder), order.Id.ToString(),
            $"Production order {order.Number}: confirmation at operation {reversal.OperationNumber} reversed ({reason})");
        await outboundEvents.ConfirmationReportedAsync(order, reversal, cancellationToken);
        await outboundEvents.OrderChangedAsync(order, "confirmation reversed", cancellationToken);
        await Db.SaveChangesAsync(cancellationToken);
        return await mapper.OrderAsync(order, cancellationToken);
    }

    public async Task<OrderDto> RecordConsumptionAsync(
        Guid orderId,
        Guid componentId,
        decimal quantity,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Execute, cancellationToken);
        var order = await data.LoadAsync(orderId, cancellationToken);
        order.RecordConsumption(componentId, quantity, clock.UtcNow, guard.ActorName);
        await Db.SaveChangesAsync(cancellationToken);
        return await mapper.OrderAsync(order, cancellationToken);
    }

    /// <summary>Consumed quantity of every backflushed component, to find what a report or reversal changed.</summary>
    private static Dictionary<Guid, decimal> BackflushedConsumption(ProductionOrder order)
    {
        var consumedQuantityByComponent = new Dictionary<Guid, decimal>();
        foreach (var component in order.Components)
        {
            if (component.IsBackflushed)
            {
                consumedQuantityByComponent[component.Id] = component.ConsumedQuantity;
            }
        }
        return consumedQuantityByComponent;
    }

    /// <summary>Hands the backflush changes to the inventory module, which posts stock and genealogy when it is used.</summary>
    private async Task PostBackflushedStockAsync(
        ProductionOrder order,
        int operationNumber,
        Dictionary<Guid, decimal> consumptionBefore,
        CancellationToken cancellationToken)
    {
        var changes = new List<ComponentConsumptionChange>();
        foreach (var component in order.Components)
        {
            if (!consumptionBefore.TryGetValue(component.Id, out var quantityBefore))
            {
                continue;
            }
            var quantityChange = component.ConsumedQuantity - quantityBefore;
            if (quantityChange != 0)
            {
                changes.Add(new ComponentConsumptionChange(component.Id, quantityChange));
            }
        }
        if (changes.Count > 0)
        {
            await materialPosting.PostBackflushAsync(order, operationNumber, changes, cancellationToken);
        }
    }

    /// <summary>The machine and operator of a start or report: as chosen, otherwise as allocated by dispatching.</summary>
    private static OperationResourceContext ResourcesOf(
        ProductionOrder order,
        OrderOperation operation,
        Guid? requestedMachineId,
        Guid? requestedOperatorId)
    {
        var machineId = requestedMachineId ?? operation.AssignedMachineId ?? operation.MachineId;
        var operatorId = requestedOperatorId ?? operation.AssignedOperatorId;
        return new OperationResourceContext(order, operation, machineId, operatorId);
    }

    /// <summary>Asks every installed readiness check (maintenance, workforce) and refuses the action when one reports a problem.</summary>
    /// <summary>
    /// Asks the business rules of a trigger point whether the action may go ahead. Called before anything is
    /// changed, because a blocking rule refuses the action with an error.
    /// </summary>
    private async Task EnforceBusinessRulesAsync(
        string triggerPoint,
        ProductionOrder order,
        OrderOperation operation,
        Guid? machineId,
        Guid? operatorId,
        IReadOnlyDictionary<string, object?>? extraFacts,
        CancellationToken cancellationToken)
    {
        var subject = new RuleSubject(
            triggerPoint,
            order.PlantId,
            order.Id,
            operation.Id,
            machineId,
            operatorId,
            null,
            null,
            extraFacts,
            "ProductionOrder",
            order.Number);
        await businessRuleGate.EnforceAsync(subject, cancellationToken);
    }

    private async Task EnsureResourcesReadyAsync(OperationResourceContext resources, CancellationToken cancellationToken)
    {
        var problems = new List<string>();
        foreach (var readinessCheck in readinessChecks)
        {
            var problemsOfCheck = await readinessCheck.ProblemsAsync(resources, cancellationToken);
            problems.AddRange(problemsOfCheck);
        }
        if (problems.Count > 0)
        {
            throw new DomainException(
                $"Operation {resources.Operation.OperationNumber} of order {resources.Order.Number} cannot run: "
                + string.Join(" ", problems));
        }
    }

    private async Task<ProductionOrder> LoadByOperationAsync(Guid operationId, CancellationToken cancellationToken)
    {
        return await data.LoadAsync(
            await data.OrderIdOfOperationAsync(operationId, cancellationToken),
            cancellationToken);
    }

    /// <summary>Machine must belong to the operation's work center; operator must be active and allowed in the order's plant.</summary>
    private async Task ValidateAllocationAsync(
        ProductionOrder order,
        OrderOperation operation,
        Guid? machineId,
        Guid? operatorId,
        CancellationToken cancellationToken)
    {
        if (machineId is { } machineIdValue)
        {
            var machine = await Db.Machines
                .AsNoTracking()
                .Where(existingMachine => existingMachine.Id == machineIdValue)
                .Select(existingMachine => new
                {
                    existingMachine.WorkCenterId,
                    existingMachine.IsActive,
                    existingMachine.Code
                })
                .FirstOrDefaultAsync(cancellationToken)
                          ?? throw new ValidationFailedException("machineId", "Machine not found.");
            if (!machine.IsActive)
            {
                throw new ValidationFailedException("machineId", $"Machine {machine.Code} is inactive.");
            }
            if (operation.WorkCenterId is { } workCenterId && machine.WorkCenterId != workCenterId)
            {
                throw new ValidationFailedException(
                    "machineId",
                    $"Machine {machine.Code} is not in the work center of operation {operation.OperationNumber}.");
            }
        }
        if (operatorId is { } operatorIdValue)
        {
            var person = await Db.Operators
                .AsNoTracking()
                .Where(@operator => @operator.Id == operatorIdValue)
                .Select(@operator => new { @operator.IsActive, @operator.PlantId, @operator.EmployeeNumber })
                .FirstOrDefaultAsync(cancellationToken)
                         ?? throw new ValidationFailedException("operatorId", "Operator not found.");
            if (!person.IsActive)
            {
                throw new ValidationFailedException("operatorId", $"Operator {person.EmployeeNumber} is inactive.");
            }
            if (person.PlantId is { } plantId && plantId != order.PlantId)
            {
                throw new ValidationFailedException(
                    "operatorId",
                    $"Operator {person.EmployeeNumber} belongs to another plant.");
            }
        }
    }

    private async Task<DispatchItemDto> SaveAsync(
        ProductionOrder order,
        Guid operationId,
        string? businessEvent,
        CancellationToken cancellationToken)
    {
        if (businessEvent is not null)
        {
            audit.Record(
                AuditAction.BusinessEvent,
                nameof(ProductionOrder),
                order.Id.ToString(),
                $"Production order {order.Number}: {businessEvent}");
        }
        await outboundEvents.OrderChangedAsync(order, businessEvent ?? "operation changed", cancellationToken);
        await Db.SaveChangesAsync(cancellationToken);
        return await ItemAsync(order, operationId, cancellationToken);
    }

    private async Task<DispatchItemDto> ItemAsync(
        ProductionOrder order,
        Guid operationId,
        CancellationToken cancellationToken)
    {
        return (await mapper.DispatchItemsAsync(
            [(order, order.GetOperation(operationId))],
            clock.UtcNow,
            cancellationToken))[0];
    }
}
