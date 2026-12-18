using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Production;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Production;

public interface IShopFloorService
{
    Task<IReadOnlyList<WorkCenterOptionDto>> WorkCentersAsync(Guid? plantId, CancellationToken ct = default);
    Task<IReadOnlyList<OperatorOptionDto>> OperatorsAsync(Guid? plantId, CancellationToken ct = default);
    /// <summary>The operator record linked to the signed-in user, if any.</summary>
    Task<OperatorOptionDto?> CurrentOperatorAsync(CancellationToken ct = default);
    Task<IReadOnlyList<DispatchItemDto>> DispatchListAsync(Guid workCenterId, bool includePending, CancellationToken ct = default);
    Task<DispatchItemDto> GetOperationAsync(Guid operationId, CancellationToken ct = default);
    Task<DispatchItemDto> DispatchAsync(Guid operationId, DispatchRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<DispatchItemDto>> ResequenceAsync(Guid workCenterId, ResequenceRequest request, CancellationToken ct = default);
    Task<DispatchItemDto> StartAsync(Guid operationId, StartRequest request, CancellationToken ct = default);
    Task<DispatchItemDto> PauseAsync(Guid operationId, string? reason, CancellationToken ct = default);
    Task<DispatchItemDto> ResumeAsync(Guid operationId, CancellationToken ct = default);
    Task<DispatchItemDto> ConfirmAsync(Guid operationId, ConfirmRequest request, CancellationToken ct = default);
    Task<DispatchItemDto> CompleteOperationAsync(Guid operationId, CancellationToken ct = default);
    Task<OrderDto> ReverseConfirmationAsync(Guid orderId, Guid confirmationId, string? reason, CancellationToken ct = default);
    Task<OrderDto> RecordConsumptionAsync(Guid orderId, Guid componentId, decimal quantity, CancellationToken ct = default);
}

/// <summary>
/// Shop-floor execution: dispatch lists per work center, machine and operator allocation, sequencing, and the
/// operator actions (start, pause, resume, report good / scrap / rework, complete), confirmation reversal and
/// manual component consumption.
/// </summary>
internal sealed class ShopFloorService(ProductionData data, ProductionMapper mapper, IAccessGuard guard, IAuditTrail audit, IClock clock, ICurrentUser user) : IShopFloorService
{
    private IApplicationDbContext Db => data.Db;

    private static readonly OrderStatus[] ExecutableStatuses = [OrderStatus.Released, OrderStatus.InProgress, OrderStatus.OnHold];

    public async Task<IReadOnlyList<WorkCenterOptionDto>> WorkCentersAsync(Guid? plantId, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Production.Read, ct);
        var wcs = await data.WorkCentersAsync(plantId, ct);
        var ids = wcs.Select(w => w.Id).ToList();
        var units = await data.CapacityUnitsAsync(ids, ct);
        var plants = await Db.Plants.AsNoTracking().ToDictionaryAsync(p => p.Id, p => p.Code, ct);
        var machines = await Db.Machines.AsNoTracking().Where(m => m.IsActive && ids.Contains(m.WorkCenterId)).OrderBy(m => m.Code)
            .Select(m => new { m.WorkCenterId, m.Id, m.Code, m.Name }).ToListAsync(ct);
        return wcs.Select(w => new WorkCenterOptionDto(w.Id, w.Code, w.Name, w.PlantId, plants.GetValueOrDefault(w.PlantId, "?"), w.LineCode, units[w.Id],
            machines.Where(m => m.WorkCenterId == w.Id).Select(m => new LookupItem(m.Id, m.Code, m.Name)).ToList())).ToList();
    }

    public async Task<IReadOnlyList<OperatorOptionDto>> OperatorsAsync(Guid? plantId, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Production.Read, ct);
        return await Db.Operators.AsNoTracking().Where(o => o.IsActive && (plantId == null || o.PlantId == null || o.PlantId == plantId))
            .OrderBy(o => o.LastName).ThenBy(o => o.FirstName)
            .Select(o => new OperatorOptionDto(o.Id, o.EmployeeNumber, o.FirstName + " " + o.LastName, o.PlantId)).ToListAsync(ct);
    }

    public async Task<OperatorOptionDto?> CurrentOperatorAsync(CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Production.Read, ct);
        if (user.UserId is not { } uid) return null;
        return await Db.Operators.AsNoTracking().Where(o => o.IsActive && o.UserId == uid)
            .Select(o => new OperatorOptionDto(o.Id, o.EmployeeNumber, o.FirstName + " " + o.LastName, o.PlantId)).FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<DispatchItemDto>> DispatchListAsync(Guid workCenterId, bool includePending, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Production.Read, ct);
        var wanted = includePending
            ? new[] { OperationStatus.Pending, OperationStatus.Ready, OperationStatus.Running, OperationStatus.Paused }
            : new[] { OperationStatus.Ready, OperationStatus.Running, OperationStatus.Paused };
        var orders = await data.OrdersWithOperations()
            .Where(o => ExecutableStatuses.Contains(o.Status) && o.Operations.Any(x => x.WorkCenterId == workCenterId && wanted.Contains(x.Status)))
            .ToListAsync(ct);
        var rows = orders.SelectMany(o => o.Operations.Where(x => x.WorkCenterId == workCenterId && wanted.Contains(x.Status)).Select(x => (o, x)));
        var items = await mapper.DispatchItemsAsync(rows, clock.UtcNow, ct);
        return Order(items).ToList();
    }

    /// <summary>Running first, then paused, then the queue: dispatch position, scheduled start, priority, due date.</summary>
    internal static IEnumerable<DispatchItemDto> Order(IEnumerable<DispatchItemDto> items) => items
        .OrderBy(i => i.Status switch { OperationStatus.Running => 0, OperationStatus.Paused => 1, OperationStatus.Ready => 2, _ => 3 })
        .ThenBy(i => i.DispatchSequence ?? int.MaxValue)
        .ThenBy(i => i.ScheduledStart ?? DateTimeOffset.MaxValue)
        .ThenBy(i => i.Priority)
        .ThenBy(i => i.DueDate ?? DateTimeOffset.MaxValue)
        .ThenBy(i => i.OrderNumber, StringComparer.Ordinal)
        .ThenBy(i => i.OperationNumber);

    public async Task<DispatchItemDto> GetOperationAsync(Guid operationId, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Production.Read, ct);
        var order = await data.LoadAsync(await data.OrderIdOfOperationAsync(operationId, ct), ct, tracking: false);
        return await ItemAsync(order, operationId, ct);
    }

    public async Task<DispatchItemDto> DispatchAsync(Guid operationId, DispatchRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Production.Plan, ct);
        var order = await LoadByOperationAsync(operationId, ct);
        var op = order.GetOperation(operationId);
        await ValidateAllocationAsync(order, op, r.MachineId, r.OperatorId, ct);
        order.Dispatch(operationId, r.MachineId, r.OperatorId, r.Sequence, clock.UtcNow, guard.ActorName);
        return await SaveAsync(order, operationId, $"operation {op.OperationNumber} dispatched", ct);
    }

    public async Task<IReadOnlyList<DispatchItemDto>> ResequenceAsync(Guid workCenterId, ResequenceRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Production.Plan, ct);
        var ids = r.OperationIds.Distinct().ToList();
        var orders = await data.OrdersWithDetails(tracking: true).Where(o => o.Operations.Any(x => ids.Contains(x.Id))).ToListAsync(ct);
        var now = clock.UtcNow;
        for (var i = 0; i < ids.Count; i++)
        {
            var order = orders.FirstOrDefault(o => o.Operations.Any(x => x.Id == ids[i])) ?? throw new NotFoundException("Operation", ids[i]);
            var op = order.GetOperation(ids[i]);
            if (op.WorkCenterId != workCenterId) throw new ValidationFailedException(nameof(r.OperationIds), $"Operation {op.OperationNumber} of order {order.Number} belongs to another work center.");
            order.Dispatch(op.Id, op.AssignedMachineId, op.AssignedOperatorId, (i + 1) * 10, now, guard.ActorName);
        }
        audit.Record(AuditAction.BusinessEvent, "WorkCenter", workCenterId.ToString(), $"Dispatch sequence changed for {ids.Count} operations");
        await Db.SaveChangesAsync(ct);
        return await DispatchListAsync(workCenterId, true, ct);
    }

    public async Task<DispatchItemDto> StartAsync(Guid operationId, StartRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Production.Execute, ct);
        var order = await LoadByOperationAsync(operationId, ct);
        var op = order.GetOperation(operationId);
        await ValidateAllocationAsync(order, op, r.MachineId, r.OperatorId, ct);
        order.StartOperation(operationId, r.MachineId, r.OperatorId, clock.UtcNow, guard.ActorName);
        return await SaveAsync(order, operationId, null, ct);
    }

    public async Task<DispatchItemDto> PauseAsync(Guid operationId, string? reason, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Production.Execute, ct);
        var order = await LoadByOperationAsync(operationId, ct);
        order.PauseOperation(operationId, reason, clock.UtcNow, guard.ActorName);
        return await SaveAsync(order, operationId, null, ct);
    }

    public async Task<DispatchItemDto> ResumeAsync(Guid operationId, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Production.Execute, ct);
        var order = await LoadByOperationAsync(operationId, ct);
        order.ResumeOperation(operationId, clock.UtcNow, guard.ActorName);
        return await SaveAsync(order, operationId, null, ct);
    }

    public async Task<DispatchItemDto> ConfirmAsync(Guid operationId, ConfirmRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Production.Execute, ct);
        var order = await LoadByOperationAsync(operationId, ct);
        var op = order.GetOperation(operationId);
        await ValidateAllocationAsync(order, op, r.MachineId, r.OperatorId, ct);
        order.Confirm(operationId, new ConfirmationData(r.GoodQuantity, r.ScrapQuantity, r.ReworkQuantity, r.ScrapReason, r.OperatorId, r.MachineId, r.LaborMinutes,
            r.IsFinal, r.Comment), clock.UtcNow, guard.ActorName);
        return await SaveAsync(order, operationId,
            $"operation {op.OperationNumber}: {r.GoodQuantity:0.###} good, {r.ScrapQuantity:0.###} scrap, {r.ReworkQuantity:0.###} rework reported" + (r.IsFinal ? " (final)" : ""), ct);
    }

    public async Task<DispatchItemDto> CompleteOperationAsync(Guid operationId, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Production.Execute, ct);
        var order = await LoadByOperationAsync(operationId, ct);
        var op = order.GetOperation(operationId);
        order.CompleteOperation(operationId, clock.UtcNow, guard.ActorName);
        return await SaveAsync(order, operationId, $"operation {op.OperationNumber} completed", ct);
    }

    public async Task<OrderDto> ReverseConfirmationAsync(Guid orderId, Guid confirmationId, string? reason, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Production.Supervise, ct);
        var order = await data.LoadAsync(orderId, ct);
        var reversal = order.Reverse(confirmationId, reason ?? "", clock.UtcNow, guard.ActorName);
        audit.Record(AuditAction.BusinessEvent, nameof(ProductionOrder), order.Id.ToString(),
            $"Production order {order.Number}: confirmation at operation {reversal.OperationNumber} reversed ({reason})");
        await Db.SaveChangesAsync(ct);
        return await mapper.OrderAsync(order, ct);
    }

    public async Task<OrderDto> RecordConsumptionAsync(Guid orderId, Guid componentId, decimal quantity, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Production.Execute, ct);
        var order = await data.LoadAsync(orderId, ct);
        order.RecordConsumption(componentId, quantity, clock.UtcNow, guard.ActorName);
        await Db.SaveChangesAsync(ct);
        return await mapper.OrderAsync(order, ct);
    }

    private async Task<ProductionOrder> LoadByOperationAsync(Guid operationId, CancellationToken ct)
        => await data.LoadAsync(await data.OrderIdOfOperationAsync(operationId, ct), ct);

    /// <summary>Machine must belong to the operation's work center; operator must be active and allowed in the order's plant.</summary>
    private async Task ValidateAllocationAsync(ProductionOrder order, OrderOperation op, Guid? machineId, Guid? operatorId, CancellationToken ct)
    {
        if (machineId is { } m)
        {
            var machine = await Db.Machines.AsNoTracking().Where(x => x.Id == m).Select(x => new { x.WorkCenterId, x.IsActive, x.Code }).FirstOrDefaultAsync(ct)
                          ?? throw new ValidationFailedException("machineId", "Machine not found.");
            if (!machine.IsActive) throw new ValidationFailedException("machineId", $"Machine {machine.Code} is inactive.");
            if (op.WorkCenterId is { } wc && machine.WorkCenterId != wc)
                throw new ValidationFailedException("machineId", $"Machine {machine.Code} is not in the work center of operation {op.OperationNumber}.");
        }
        if (operatorId is { } o)
        {
            var person = await Db.Operators.AsNoTracking().Where(x => x.Id == o).Select(x => new { x.IsActive, x.PlantId, x.EmployeeNumber }).FirstOrDefaultAsync(ct)
                         ?? throw new ValidationFailedException("operatorId", "Operator not found.");
            if (!person.IsActive) throw new ValidationFailedException("operatorId", $"Operator {person.EmployeeNumber} is inactive.");
            if (person.PlantId is { } p && p != order.PlantId) throw new ValidationFailedException("operatorId", $"Operator {person.EmployeeNumber} belongs to another plant.");
        }
    }

    private async Task<DispatchItemDto> SaveAsync(ProductionOrder order, Guid operationId, string? businessEvent, CancellationToken ct)
    {
        if (businessEvent is not null) audit.Record(AuditAction.BusinessEvent, nameof(ProductionOrder), order.Id.ToString(), $"Production order {order.Number}: {businessEvent}");
        await Db.SaveChangesAsync(ct);
        return await ItemAsync(order, operationId, ct);
    }

    private async Task<DispatchItemDto> ItemAsync(ProductionOrder order, Guid operationId, CancellationToken ct)
        => (await mapper.DispatchItemsAsync([(order, order.GetOperation(operationId))], clock.UtcNow, ct))[0];
}
