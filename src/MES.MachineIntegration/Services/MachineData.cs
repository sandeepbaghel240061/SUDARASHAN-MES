using MES.Application.Abstractions;
using MES.Domain.Machines;
using Microsoft.EntityFrameworkCore;

namespace MES.MachineIntegration.Services;

/// <summary>Where a machine sits in the organization.</summary>
internal sealed record MachinePlace(
    Guid MachineId,
    string Code,
    string Name,
    Guid WorkCenterId,
    string WorkCenterCode,
    string WorkCenterName,
    Guid ProductionLineId,
    Guid PlantId,
    bool IsActive);

/// <summary>Shared lookups for the machine integration services.</summary>
internal sealed class MachineData(IApplicationDbContext dbContext)
{
    public IApplicationDbContext Db => dbContext;

    public IQueryable<MachineConnection> ConnectionsWithDetails(bool tracking)
    {
        IQueryable<MachineConnection> query;
        if (tracking)
        {
            query = dbContext.MachineConnections;
        }
        else
        {
            query = dbContext.MachineConnections.AsNoTracking();
        }
        return query
            .Include(machineConnection => machineConnection.Tags)
            .Include(machineConnection => machineConnection.AlarmRules)
            .Include(machineConnection => machineConnection.Handshakes)
            .AsSplitQuery();
    }

    /// <summary>Machines with work center, line and plant. All machines when no ids are given.</summary>
    public async Task<Dictionary<Guid, MachinePlace>> MachinePlacesAsync(
        IReadOnlyCollection<Guid>? machineIds,
        CancellationToken cancellationToken)
    {
        var machines = dbContext.Machines.AsQueryable();
        if (machineIds is not null)
        {
            // Filter on the machine table itself; EF cannot translate a filter on the projected record.
            machines = machines.Where(machine => machineIds.Contains(machine.Id));
        }
        var query =
            from machine in machines
            join workCenter in dbContext.WorkCenters on machine.WorkCenterId equals workCenter.Id
            join productionLine in dbContext.ProductionLines on workCenter.ProductionLineId equals productionLine.Id
            join productionArea in dbContext.ProductionAreas on productionLine.ProductionAreaId equals productionArea.Id
            join factory in dbContext.Factories on productionArea.FactoryId equals factory.Id
            select new MachinePlace(
                machine.Id,
                machine.Code,
                machine.Name,
                workCenter.Id,
                workCenter.Code,
                workCenter.Name,
                productionLine.Id,
                factory.PlantId,
                machine.IsActive);
        var places = await query.AsNoTracking().ToListAsync(cancellationToken);
        return places.ToDictionary(machinePlace => machinePlace.MachineId);
    }

    public async Task<MachinePlace?> MachinePlaceAsync(Guid machineId, CancellationToken cancellationToken)
    {
        var places = await MachinePlacesAsync([machineId], cancellationToken);
        return places.GetValueOrDefault(machineId);
    }

    public async Task<Dictionary<Guid, string>> PlantCodesAsync(CancellationToken cancellationToken)
    {
        return await dbContext.Plants
            .AsNoTracking()
            .ToDictionaryAsync(plant => plant.Id, plant => plant.Code, cancellationToken);
    }

    /// <summary>The next number of a series, for example AN-000123.</summary>
    public async Task<string> NextAndonNumberAsync(CancellationToken cancellationToken)
    {
        var lastNumber = await dbContext.AndonCalls
            .Where(andonCall => andonCall.Number.StartsWith("AN-"))
            .OrderByDescending(andonCall => andonCall.Number)
            .Select(andonCall => andonCall.Number)
            .FirstOrDefaultAsync(cancellationToken);
        var nextSequence = 1;
        if (lastNumber is not null && int.TryParse(lastNumber.AsSpan(3), out var lastSequence))
        {
            nextSequence = lastSequence + 1;
        }
        return "AN-" + nextSequence.ToString("D6");
    }
}
