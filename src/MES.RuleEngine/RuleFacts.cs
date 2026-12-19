using MES.Application.Abstractions;
using MES.Domain.Machines;
using MES.Domain.ProcessEngine.Expressions;
using Microsoft.EntityFrameworkCore;

namespace MES.RuleEngine;

/// <summary>The trigger points of the rule engine and the facts each one offers to rule conditions.</summary>
public static class RuleCatalog
{
    private static readonly RuleFactDto[] OperationFacts =
    [
        new("order.number", "Production order number"),
        new("order.status", "Order status (Released, InProgress, ...)"),
        new("order.quantity", "Ordered quantity"),
        new("order.batchNumber", "Batch number of the order"),
        new("operation.number", "Operation number"),
        new("operation.name", "Operation name"),
        new("operation.status", "Operation status (Ready, Running, Paused, ...)"),
        new("operation.skillCode", "Skill the operation needs"),
        new("operation.goodQuantity", "Good quantity reported so far"),
        new("operation.scrapQuantity", "Scrap quantity reported so far"),
        new("machine.code", "Machine code (when a machine is chosen)"),
        new("machine.status", "Machine state: Running, Idle, Setup, Down, Offline or Unknown"),
        new("machine.isConnected", "True when the edge gateway reports the machine connected"),
        new("machine.hasFault", "True when the machine reports a fault"),
        new("tag.<TAG_CODE>", "Live value of any tag of the machine, for example tag.TORQUE_RESULT"),
        new("operator.employeeNumber", "Employee number of the operator"),
        new("operator.name", "Name of the operator"),
    ];

    public static IReadOnlyList<TriggerPointDto> TriggerPoints { get; } =
    [
        new(
            RuleTriggerPoints.OperationStart,
            "Operation start",
            "Asked before an operator starts an operation. A blocking rule stops the start.",
            OperationFacts),
        new(
            RuleTriggerPoints.ProductionReport,
            "Production report",
            "Asked before good, scrap or rework is reported on an operation. Adds the reported quantities.",
            [
                .. OperationFacts,
                new RuleFactDto("report.good", "Good quantity in this report"),
                new RuleFactDto("report.scrap", "Scrap quantity in this report"),
                new RuleFactDto("report.rework", "Rework quantity in this report"),
                new RuleFactDto("report.isFinal", "True when this report ends the operation"),
            ]),
        new(
            RuleTriggerPoints.OperationComplete,
            "Operation completion",
            "Asked before an operation is completed (the final report or the complete action). For example: BLOCK when machine.status = \"Down\".",
            [
                .. OperationFacts,
                new RuleFactDto("report.isFinal", "True when this is the final report"),
            ]),
        new(
            RuleTriggerPoints.MaterialConsumption,
            "Material consumption",
            "Asked before material is issued to a production order. For example: BLOCK when lot.isExpired.",
            [
                new RuleFactDto("order.number", "Production order number"),
                new RuleFactDto("order.status", "Order status"),
                new RuleFactDto("material.code", "Code of the material issued"),
                new RuleFactDto("lot.number", "Lot number (when a lot is chosen)"),
                new RuleFactDto("lot.status", "Lot status (Quarantine, Released, Blocked, Expired, Rejected)"),
                new RuleFactDto("lot.isExpired", "True when the lot's expiry date has passed"),
                new RuleFactDto("lot.expiresOn", "Expiry date of the lot"),
                new RuleFactDto("issue.quantity", "Quantity being issued"),
            ]),
        new(
            RuleTriggerPoints.Process,
            "Process rule evaluation",
            "Asked by the 'Rule evaluation' step of a process. The facts are the process variables.",
            [new RuleFactDto("<variable>", "Every variable of the process")]),
    ];

    public static bool IsKnownTriggerPoint(string triggerPoint)
    {
        return TriggerPoints.Any(point => point.Code == triggerPoint);
    }
}

/// <summary>Loads the facts of a rule subject: the records it refers to, the machine's live values and the extra facts.</summary>
internal sealed class RuleFactsBuilder(IApplicationDbContext dbContext)
{
    public async Task<ExpressionScope> BuildAsync(RuleSubject subject, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var scope = new ExpressionScope(now);
        scope.Set("trigger", subject.TriggerPoint);

        MES.Domain.Production.ProductionOrder? order = null;
        if (subject.ProductionOrderId is { } orderId)
        {
            order = await dbContext.ProductionOrders.AsNoTracking()
                .FirstOrDefaultAsync(candidate => candidate.Id == orderId, cancellationToken);
            if (order is not null)
            {
                scope.Set("order.number", order.Number);
                scope.Set("order.status", order.Status);
                scope.Set("order.quantity", order.Quantity);
                scope.Set("order.batchNumber", order.BatchNumber);
            }
        }
        Guid? machineId = subject.MachineId;
        if (subject.OrderOperationId is { } operationId && subject.ProductionOrderId is { } owningOrderId)
        {
            var operation = await dbContext.ProductionOrders.AsNoTracking()
                .Where(candidate => candidate.Id == owningOrderId)
                .SelectMany(candidate => candidate.Operations)
                .FirstOrDefaultAsync(candidate => candidate.Id == operationId, cancellationToken);
            if (operation is not null)
            {
                scope.Set("operation.number", (decimal)operation.OperationNumber);
                scope.Set("operation.name", operation.Name);
                scope.Set("operation.status", operation.Status);
                scope.Set("operation.skillCode", operation.SkillCode);
                scope.Set("operation.goodQuantity", operation.GoodQuantity);
                scope.Set("operation.scrapQuantity", operation.ScrapQuantity);
                machineId ??= operation.AssignedMachineId ?? operation.MachineId;
            }
        }
        if (machineId is { } resolvedMachineId)
        {
            await AddMachineFactsAsync(scope, resolvedMachineId, cancellationToken);
        }
        if (subject.OperatorId is { } operatorId)
        {
            var operatorRecord = await dbContext.Operators.AsNoTracking()
                .FirstOrDefaultAsync(candidate => candidate.Id == operatorId, cancellationToken);
            if (operatorRecord is not null)
            {
                scope.Set("operator.employeeNumber", operatorRecord.EmployeeNumber);
                scope.Set("operator.name", operatorRecord.FullName);
            }
        }
        if (subject.MaterialId is { } materialId)
        {
            var material = await dbContext.Materials.AsNoTracking()
                .FirstOrDefaultAsync(candidate => candidate.Id == materialId, cancellationToken);
            scope.Set("material.code", material?.Code);
        }
        if (subject.MaterialLotId is { } lotId)
        {
            var lot = await dbContext.MaterialLots.AsNoTracking()
                .FirstOrDefaultAsync(candidate => candidate.Id == lotId, cancellationToken);
            if (lot is not null)
            {
                var today = DateOnly.FromDateTime(now.UtcDateTime);
                scope.Set("lot.number", lot.LotNumber);
                scope.Set("lot.status", lot.Status);
                scope.Set("lot.expiresOn", lot.ExpiresOn);
                scope.Set("lot.isExpired", lot.ExpiresOn is { } expiresOn && expiresOn < today);
            }
        }
        if (subject.ExtraFacts is not null)
        {
            foreach (var (name, value) in subject.ExtraFacts)
            {
                scope.Set(name, value);
            }
        }
        return scope;
    }

    private async Task AddMachineFactsAsync(ExpressionScope scope, Guid machineId, CancellationToken cancellationToken)
    {
        var machine = await dbContext.Machines.AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Id == machineId, cancellationToken);
        if (machine is null)
        {
            return;
        }
        scope.Set("machine.code", machine.Code);
        var status = await dbContext.MachineStatuses.AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Id == machineId, cancellationToken);
        scope.Set("machine.status", status?.State ?? MachineState.Unknown);
        scope.Set("machine.isConnected", status?.IsConnected ?? false);
        scope.Set("machine.hasFault", status?.HasFault ?? false);

        var tags = await dbContext.MachineConnections.AsNoTracking()
            .Where(connection => connection.MachineId == machineId)
            .SelectMany(connection => connection.Tags)
            .Select(tag => new { tag.Id, tag.Code })
            .ToListAsync(cancellationToken);
        if (tags.Count == 0)
        {
            return;
        }
        var tagIds = tags.Select(tag => tag.Id).ToList();
        var snapshots = await dbContext.TagSnapshots.AsNoTracking()
            .Where(snapshot => tagIds.Contains(snapshot.Id) && snapshot.Quality == TagQuality.Good)
            .ToListAsync(cancellationToken);
        foreach (var snapshot in snapshots)
        {
            var code = tags.First(tag => tag.Id == snapshot.Id).Code;
            scope.Set($"tag.{code}", snapshot.NumericValue is { } number ? number : snapshot.Value);
        }
    }
}
