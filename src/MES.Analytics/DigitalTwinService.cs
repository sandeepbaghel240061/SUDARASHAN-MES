using MES.Application.Abstractions;
using MES.Domain.Machines;
using MES.Domain.Production;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Analytics;

public interface IDigitalTwinService
{
    /// <summary>The plant, from plants down to machines, with live state, open Andon calls and orders in progress.</summary>
    Task<DigitalTwinDto> GetSnapshotAsync(Guid? plantId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Builds the digital twin: a live picture of the organization hierarchy. A machine's health comes from its state
/// and its open Andon calls; every level above shows the worst health below it.
/// </summary>
internal sealed class DigitalTwinService(IApplicationDbContext db, IAccessGuard guard, IClock clock) : IDigitalTwinService
{
    public async Task<DigitalTwinDto> GetSnapshotAsync(Guid? plantId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Analytics.Read, cancellationToken);
        await guard.DemandAsync(Permissions.Organization.Read, cancellationToken);

        var plants = await db.Plants.AsNoTracking()
            .Where(plant => plantId == null || plant.Id == plantId)
            .OrderBy(plant => plant.Code)
            .Select(plant => new { plant.Id, plant.Code, plant.Name })
            .ToListAsync(cancellationToken);
        var plantIds = plants.Select(plant => plant.Id).ToList();
        var factories = await db.Factories.AsNoTracking()
            .Where(factory => plantIds.Contains(factory.PlantId))
            .OrderBy(factory => factory.Code)
            .Select(factory => new { factory.Id, factory.PlantId, factory.Code, factory.Name })
            .ToListAsync(cancellationToken);
        var factoryIds = factories.Select(factory => factory.Id).ToList();
        var areas = await db.ProductionAreas.AsNoTracking()
            .Where(area => factoryIds.Contains(area.FactoryId))
            .OrderBy(area => area.Code)
            .Select(area => new { area.Id, area.FactoryId, area.Code, area.Name })
            .ToListAsync(cancellationToken);
        var areaIds = areas.Select(area => area.Id).ToList();
        var lines = await db.ProductionLines.AsNoTracking()
            .Where(line => areaIds.Contains(line.ProductionAreaId))
            .OrderBy(line => line.Code)
            .Select(line => new { line.Id, line.ProductionAreaId, line.Code, line.Name })
            .ToListAsync(cancellationToken);
        var lineIds = lines.Select(line => line.Id).ToList();
        var workCenters = await db.WorkCenters.AsNoTracking()
            .Where(workCenter => lineIds.Contains(workCenter.ProductionLineId))
            .OrderBy(workCenter => workCenter.Code)
            .Select(workCenter => new { workCenter.Id, workCenter.ProductionLineId, workCenter.Code, workCenter.Name })
            .ToListAsync(cancellationToken);
        var workCenterIds = workCenters.Select(workCenter => workCenter.Id).ToList();
        var machines = await db.Machines.AsNoTracking()
            .Where(machine => workCenterIds.Contains(machine.WorkCenterId))
            .OrderBy(machine => machine.Code)
            .Select(machine => new { machine.Id, machine.WorkCenterId, machine.Code, machine.Name })
            .ToListAsync(cancellationToken);
        var machineIds = machines.Select(machine => machine.Id).ToList();

        var machineStatuses = await db.MachineStatuses.AsNoTracking()
            .Where(status => machineIds.Contains(status.Id))
            .ToDictionaryAsync(status => status.Id, cancellationToken);
        var openCalls = await db.AndonCalls.AsNoTracking()
            .Where(call => call.Status != AndonStatus.Resolved && plantIds.Contains(call.PlantId))
            .Select(call => new { call.MachineId, call.WorkCenterId, call.ProductionLineId, call.Status })
            .ToListAsync(cancellationToken);
        var ordersInProgress = await db.ProductionOrders.AsNoTracking()
            .Where(order => order.Status == OrderStatus.InProgress && order.ProductionLineId != null && lineIds.Contains(order.ProductionLineId.Value))
            .GroupBy(order => order.ProductionLineId!.Value)
            .Select(group => new { LineId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.LineId, group => group.Count, cancellationToken);

        // Machine nodes first, then every parent level from the bottom up.
        var machineNodesByWorkCenter = machines
            .GroupBy(machine => machine.WorkCenterId)
            .ToDictionary(
                group => group.Key,
                group => group.Select(machine =>
                {
                    machineStatuses.TryGetValue(machine.Id, out var status);
                    var callsAtMachine = openCalls.Where(call => call.MachineId == machine.Id).ToList();
                    return new TwinNodeDto(
                        machine.Id,
                        TwinNodeKind.Machine,
                        machine.Code,
                        machine.Name,
                        MachineHealth(status?.State, callsAtMachine.Select(call => call.Status)),
                        status?.State.ToString(),
                        status?.StateSinceUtc,
                        callsAtMachine.Count,
                        0,
                        []);
                }).ToList());

        var workCenterNodesByLine = workCenters
            .GroupBy(workCenter => workCenter.ProductionLineId)
            .ToDictionary(
                group => group.Key,
                group => group.Select(workCenter =>
                {
                    var children = machineNodesByWorkCenter.GetValueOrDefault(workCenter.Id) ?? [];
                    var callsAtWorkCenterOnly = openCalls.Count(call => call.WorkCenterId == workCenter.Id && call.MachineId == null);
                    return Roll(workCenter.Id, TwinNodeKind.WorkCenter, workCenter.Code, workCenter.Name, children, callsAtWorkCenterOnly, 0);
                }).ToList());

        var lineNodesByArea = lines
            .GroupBy(line => line.ProductionAreaId)
            .ToDictionary(
                group => group.Key,
                group => group.Select(line =>
                {
                    var children = workCenterNodesByLine.GetValueOrDefault(line.Id) ?? [];
                    var callsAtLineOnly = openCalls.Count(call => call.ProductionLineId == line.Id && call.WorkCenterId == null && call.MachineId == null);
                    return Roll(line.Id, TwinNodeKind.Line, line.Code, line.Name, children, callsAtLineOnly, ordersInProgress.GetValueOrDefault(line.Id));
                }).ToList());

        var areaNodesByFactory = areas
            .GroupBy(area => area.FactoryId)
            .ToDictionary(
                group => group.Key,
                group => group.Select(area =>
                    Roll(area.Id, TwinNodeKind.Area, area.Code, area.Name, lineNodesByArea.GetValueOrDefault(area.Id) ?? [], 0, 0)).ToList());

        var factoryNodesByPlant = factories
            .GroupBy(factory => factory.PlantId)
            .ToDictionary(
                group => group.Key,
                group => group.Select(factory =>
                    Roll(factory.Id, TwinNodeKind.Factory, factory.Code, factory.Name, areaNodesByFactory.GetValueOrDefault(factory.Id) ?? [], 0, 0)).ToList());

        var plantNodes = plants
            .Select(plant => Roll(plant.Id, TwinNodeKind.Plant, plant.Code, plant.Name, factoryNodesByPlant.GetValueOrDefault(plant.Id) ?? [], 0, 0))
            .ToList();

        var machineCount = machines.Count;
        var machinesRunning = machineStatuses.Values.Count(status => status.State == MachineState.Running);
        var machinesDown = machineStatuses.Values.Count(status => status.State == MachineState.Down);
        return new DigitalTwinDto(clock.UtcNow, machineCount, machinesRunning, machinesDown, openCalls.Count, plantNodes);
    }

    private static TwinNodeDto Roll(
        Guid id,
        TwinNodeKind kind,
        string code,
        string name,
        IReadOnlyList<TwinNodeDto> children,
        int ownOpenCalls,
        int ownOrdersInProgress)
    {
        var worstHealth = children.Count == 0 ? TwinHealth.Unknown : children.Max(child => child.Health);
        if (ownOpenCalls > 0 && worstHealth < TwinHealth.Warning)
        {
            worstHealth = TwinHealth.Warning;
        }
        var openCalls = ownOpenCalls + children.Sum(child => child.OpenAndonCalls);
        var orders = ownOrdersInProgress + children.Sum(child => child.OrdersInProgress);
        return new TwinNodeDto(id, kind, code, name, worstHealth, null, null, openCalls, orders, children);
    }

    /// <summary>Running and idle are fine, setup is a warning, down is critical; an unanswered Andon call is critical.</summary>
    internal static TwinHealth MachineHealth(MachineState? state, IEnumerable<AndonStatus> openCallStatuses)
    {
        var health = state switch
        {
            MachineState.Running or MachineState.Idle => TwinHealth.Ok,
            MachineState.Setup => TwinHealth.Warning,
            MachineState.Down => TwinHealth.Critical,
            _ => TwinHealth.Unknown,
        };
        foreach (var callStatus in openCallStatuses)
        {
            var callHealth = callStatus == AndonStatus.Open ? TwinHealth.Critical : TwinHealth.Warning;
            if (callHealth > health)
            {
                health = callHealth;
            }
        }
        return health;
    }
}
