using MES.Application.Abstractions;
using MES.Domain.Engineering;
using MES.Domain.Maintenance;
using MES.Domain.MasterData;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MES.Maintenance;

/// <summary>
/// The maintenance side of production execution. Before an operation starts it checks the equipment linked to the
/// machine (not down, not under maintenance, not retired, calibration valid) and every tool the routing operation
/// names (status, calibration and life). When production is reported it counts the use of those tools and of the
/// tools mounted on the machine.
/// </summary>
internal sealed class MaintenanceProductionIntegration(
    MaintenanceData data,
    IAccessGuard guard,
    ILogger<MaintenanceProductionIntegration> logger) : IOperationReadinessCheck, IOperationUsageRecorder
{
    private IApplicationDbContext Db => data.Db;

    public async Task<IReadOnlyList<string>> ProblemsAsync(
        OperationResourceContext context,
        CancellationToken cancellationToken = default)
    {
        var problems = new List<string>();
        if (!context.IsStart)
        {
            return problems;
        }
        var today = data.Today;
        if (context.MachineId is { } machineId)
        {
            var equipmentOfMachine = await Db.Equipment
                .AsNoTracking()
                .Where(equipment => equipment.MachineId == machineId)
                .ToListAsync(cancellationToken);
            foreach (var equipment in equipmentOfMachine)
            {
                switch (equipment.Status)
                {
                    case EquipmentStatus.Down:
                        problems.Add($"Equipment {equipment.Code} is down (breakdown reported).");
                        break;
                    case EquipmentStatus.UnderMaintenance:
                        problems.Add($"Equipment {equipment.Code} is under maintenance.");
                        break;
                    case EquipmentStatus.Retired:
                        problems.Add($"Equipment {equipment.Code} is retired.");
                        break;
                }
                if (equipment.IsCalibrationBlocking(today))
                {
                    var reason = equipment.LastCalibrationResult == CalibrationResult.Fail
                        ? "failed its last calibration"
                        : $"is not calibrated (due {equipment.CalibrationDueOn?.ToString("yyyy-MM-dd") ?? "now"})";
                    problems.Add($"Equipment {equipment.Code} {reason}.");
                }
            }
        }
        var requiredTools = await RequiredToolsAsync(context.Operation.RoutingOperationId, cancellationToken);
        foreach (var tool in requiredTools)
        {
            problems.AddRange(tool.UsageProblems(today));
        }
        return problems;
    }

    public async Task ProductionReportedAsync(
        OperationResourceContext context,
        decimal reportedQuantity,
        CancellationToken cancellationToken = default)
    {
        var toolIds = new HashSet<Guid>();
        var requiredToolIds = await RequiredToolIdsAsync(context.Operation.RoutingOperationId, cancellationToken);
        foreach (var requiredToolId in requiredToolIds)
        {
            toolIds.Add(requiredToolId);
        }
        if (context.MachineId is { } machineId)
        {
            var mountedToolIds = await Db.Tools
                .Where(tool => tool.AssignedMachineId == machineId && tool.Status != ToolStatus.Retired)
                .Select(tool => tool.Id)
                .ToListAsync(cancellationToken);
            foreach (var mountedToolId in mountedToolIds)
            {
                toolIds.Add(mountedToolId);
            }
        }
        if (toolIds.Count == 0)
        {
            return;
        }
        var tools = await Db.Tools.Where(tool => toolIds.Contains(tool.Id)).ToListAsync(cancellationToken);
        var now = data.Now;
        foreach (var tool in tools)
        {
            var crossedLimit = tool.RecordUsage(reportedQuantity, now);
            Db.ToolUsageRecords.Add(new ToolUsageRecord(
                tool.Id,
                reportedQuantity,
                tool.UsageCount,
                context.Order.Id,
                context.Order.Number,
                context.Operation.Id,
                context.Operation.OperationNumber,
                context.MachineId,
                context.OperatorId,
                now,
                guard.ActorName));
            if (crossedLimit)
            {
                logger.LogInformation(
                    "Tool {ToolCode} reached {UsedPercent}% of its life ({UsageCount} of {LifeLimit}).",
                    tool.Code,
                    tool.LifeUsedPercent,
                    tool.UsageCount,
                    tool.LifeLimit);
            }
        }
    }

    private async Task<IReadOnlyList<Guid>> RequiredToolIdsAsync(Guid? routingOperationId, CancellationToken cancellationToken)
    {
        if (routingOperationId is not { } routingOperationIdValue)
        {
            return [];
        }
        return await Db.Routings
            .AsNoTracking()
            .SelectMany(routing => routing.Revisions)
            .SelectMany(revision => revision.Operations)
            .Where(routingOperation => routingOperation.Id == routingOperationIdValue)
            .SelectMany(routingOperation => routingOperation.Tools)
            .Where(toolRequirement => toolRequirement.ToolId != null)
            .Select(toolRequirement => toolRequirement.ToolId!.Value)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<Tool>> RequiredToolsAsync(Guid? routingOperationId, CancellationToken cancellationToken)
    {
        var toolIds = await RequiredToolIdsAsync(routingOperationId, cancellationToken);
        if (toolIds.Count == 0)
        {
            return [];
        }
        return await Db.Tools
            .AsNoTracking()
            .Where(tool => toolIds.Contains(tool.Id))
            .ToListAsync(cancellationToken);
    }
}
