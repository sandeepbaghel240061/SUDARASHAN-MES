using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Common;
using MES.Domain.Machines;
using MES.Domain.Production;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.MachineIntegration.Services;

public interface IAndonService
{
    Task<IReadOnlyList<LineOptionDto>> LinesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AndonCallDto>> CallsAsync(AndonFilter filter, CancellationToken cancellationToken = default);
    Task<AndonCallDto> GetCallAsync(Guid callId, CancellationToken cancellationToken = default);
    Task<AndonCallDto> RaiseAsync(RaiseAndonRequest request, CancellationToken cancellationToken = default);
    Task<AndonCallDto> AcknowledgeAsync(Guid callId, CancellationToken cancellationToken = default);
    Task<AndonCallDto> ResolveAsync(Guid callId, ResolveAndonRequest request, CancellationToken cancellationToken = default);

    /// <summary>Andon board of a production line for the current shift (the last 8 hours when no shift is running).</summary>
    Task<AndonBoardDto> BoardAsync(Guid productionLineId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AndonRuleDto>> RulesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<string>> RoleNamesAsync(CancellationToken cancellationToken = default);
    Task<AndonRuleDto> CreateRuleAsync(AndonRuleRequest request, CancellationToken cancellationToken = default);
    Task<AndonRuleDto> UpdateRuleAsync(Guid ruleId, AndonRuleRequest request, CancellationToken cancellationToken = default);
}

/// <summary>
/// Andon: calls for help raised by operators or machine alarms, acknowledged and resolved by responders, escalated
/// by the escalation rules; and the Andon board of a line (target against actual, scrap, downtime, machine states,
/// cycle time, takt time and OEE for the current shift).
/// </summary>
internal sealed class AndonService(
    MachineData data,
    MachineMonitoringService monitoring,
    AndonEscalator escalator,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock,
    IUserDirectory userDirectory,
    ILiveUpdatePublisher liveUpdates) : IAndonService
{
    private IApplicationDbContext Db => data.Db;

    public async Task<IReadOnlyList<LineOptionDto>> LinesAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Andon.Read, cancellationToken);
        var lines = await (
            from productionLine in Db.ProductionLines.AsNoTracking()
            join productionArea in Db.ProductionAreas on productionLine.ProductionAreaId equals productionArea.Id
            join factory in Db.Factories on productionArea.FactoryId equals factory.Id
            join plant in Db.Plants on factory.PlantId equals plant.Id
            where productionLine.IsActive
            orderby plant.Code, productionLine.Code
            select new LineOptionDto(productionLine.Id, productionLine.Code, productionLine.Name, plant.Id, plant.Code))
            .ToListAsync(cancellationToken);
        return lines;
    }

    public async Task<IReadOnlyList<AndonCallDto>> CallsAsync(AndonFilter filter, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Andon.Read, cancellationToken);
        var query = Db.AndonCalls.AsNoTracking();
        if (filter.PlantId is not null)
        {
            query = query.Where(andonCall => andonCall.PlantId == filter.PlantId);
        }
        if (filter.ProductionLineId is not null)
        {
            query = query.Where(andonCall => andonCall.ProductionLineId == filter.ProductionLineId);
        }
        if (filter.OpenOnly)
        {
            query = query.Where(andonCall => andonCall.Status != AndonStatus.Resolved);
        }
        var calls = await query
            .OrderByDescending(andonCall => andonCall.RaisedAtUtc)
            .Take(Math.Clamp(filter.Take, 1, 1000))
            .ToListAsync(cancellationToken);
        return await ToDtosAsync(calls, cancellationToken);
    }

    public async Task<AndonCallDto> GetCallAsync(Guid callId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Andon.Read, cancellationToken);
        var call = await LoadCallAsync(callId, tracking: false, cancellationToken);
        var callDtos = await ToDtosAsync([call], cancellationToken);
        return callDtos[0];
    }

    public async Task<AndonCallDto> RaiseAsync(RaiseAndonRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Andon.Raise, cancellationToken);
        var location = await ResolveLocationAsync(request, cancellationToken);
        var now = clock.UtcNow;
        var number = await data.NextAndonNumberAsync(cancellationToken);
        var call = new AndonCall(
            number,
            location,
            request.Category,
            AndonSource.Operator,
            request.Message,
            guard.ActorName,
            now);
        Db.AndonCalls.Add(call);
        var rules = await escalator.ActiveRulesAsync(cancellationToken);
        var locationText = await escalator.LocationTextAsync(call, cancellationToken);
        await escalator.EscalateAsync(call, rules, locationText, now, cancellationToken);
        await Db.SaveChangesAsync(cancellationToken);
        await liveUpdates.AndonChangedAsync(call.Id, cancellationToken);
        return await GetCallAsync(call.Id, cancellationToken);
    }

    public async Task<AndonCallDto> AcknowledgeAsync(Guid callId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Andon.Respond, cancellationToken);
        var call = await LoadCallAsync(callId, tracking: true, cancellationToken);
        call.Acknowledge(guard.ActorName, clock.UtcNow);
        await Db.SaveChangesAsync(cancellationToken);
        await liveUpdates.AndonChangedAsync(call.Id, cancellationToken);
        return await GetCallAsync(callId, cancellationToken);
    }

    public async Task<AndonCallDto> ResolveAsync(
        Guid callId,
        ResolveAndonRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Andon.Respond, cancellationToken);
        var call = await LoadCallAsync(callId, tracking: true, cancellationToken);
        call.Resolve(guard.ActorName, request.Resolution, clock.UtcNow);
        await Db.SaveChangesAsync(cancellationToken);
        await liveUpdates.AndonChangedAsync(call.Id, cancellationToken);
        return await GetCallAsync(callId, cancellationToken);
    }

    // ---- board ---------------------------------------------------------------------------------

    public async Task<AndonBoardDto> BoardAsync(Guid productionLineId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Andon.Read, cancellationToken);
        var line = await (
            from productionLine in Db.ProductionLines.AsNoTracking()
            join productionArea in Db.ProductionAreas on productionLine.ProductionAreaId equals productionArea.Id
            join factory in Db.Factories on productionArea.FactoryId equals factory.Id
            join plant in Db.Plants on factory.PlantId equals plant.Id
            where productionLine.Id == productionLineId
            select new { productionLine.Id, productionLine.Code, productionLine.Name, productionLine.TaktTimeSeconds, PlantId = plant.Id, plant.TimeZoneId })
            .FirstOrDefaultAsync(cancellationToken);
        if (line is null)
        {
            throw new NotFoundException("Production line", productionLineId);
        }

        var now = clock.UtcNow;
        var (shiftName, periodStart, periodEnd) = await CurrentPeriodAsync(line.PlantId, line.TimeZoneId, now, cancellationToken);
        var effectiveEnd = now < periodEnd ? now : periodEnd;

        var workCenters = await Db.WorkCenters
            .AsNoTracking()
            .Where(workCenter => workCenter.ProductionLineId == productionLineId && workCenter.IsActive)
            .OrderBy(workCenter => workCenter.Code)
            .ToListAsync(cancellationToken);
        var workCenterIds = workCenters.Select(workCenter => workCenter.Id).ToList();

        var allPlaces = await data.MachinePlacesAsync(null, cancellationToken);
        var linePlaces = allPlaces.Values
            .Where(machinePlace => machinePlace.ProductionLineId == productionLineId && machinePlace.IsActive)
            .ToList();
        var machineIds = linePlaces.Select(machinePlace => machinePlace.MachineId).ToList();
        var machinesWithConnection = await Db.MachineConnections
            .AsNoTracking()
            .Where(machineConnection => machineIds.Contains(machineConnection.MachineId))
            .Select(machineConnection => machineConnection.MachineId)
            .Distinct()
            .ToListAsync(cancellationToken);
        var machineOverviews = await monitoring.BuildOverviewsAsync(
            linePlaces,
            machinesWithConnection.ToHashSet(),
            cancellationToken);

        var confirmations = await (
            from productionOrder in Db.ProductionOrders.AsNoTracking()
            from confirmation in productionOrder.Confirmations
            where confirmation.WorkCenterId != null
                && workCenterIds.Contains(confirmation.WorkCenterId.Value)
                && confirmation.ConfirmedAtUtc >= periodStart
                && confirmation.ConfirmedAtUtc <= effectiveEnd
            select new { WorkCenterId = confirmation.WorkCenterId!.Value, confirmation.GoodQuantity, confirmation.ScrapQuantity })
            .ToListAsync(cancellationToken);

        var runningOperations = await (
            from productionOrder in Db.ProductionOrders.AsNoTracking()
            from orderOperation in productionOrder.Operations
            where orderOperation.WorkCenterId != null
                && workCenterIds.Contains(orderOperation.WorkCenterId.Value)
                && orderOperation.Status == OperationStatus.Running
            select new
            {
                WorkCenterId = orderOperation.WorkCenterId!.Value,
                productionOrder.Number,
                orderOperation.CycleTimeSeconds,
                orderOperation.BaseQuantity
            })
            .ToListAsync(cancellationToken);

        var stateRecords = await Db.MachineStateRecords
            .AsNoTracking()
            .Where(machineStateRecord => machineIds.Contains(machineStateRecord.MachineId)
                && machineStateRecord.StartUtc < effectiveEnd
                && (machineStateRecord.EndUtc == null || machineStateRecord.EndUtc > periodStart))
            .ToListAsync(cancellationToken);

        var openCalls = await CallsAsync(new AndonFilter(line.PlantId, productionLineId, true, 100), cancellationToken);
        var plannedMinutes = Math.Max(0, (effectiveEnd - periodStart).TotalMinutes);
        double? lineTaktSeconds = null;
        if (line.TaktTimeSeconds is { } taktSeconds && taktSeconds > 0)
        {
            lineTaktSeconds = (double)taktSeconds;
        }

        var stations = new List<AndonStationDto>();
        foreach (var workCenter in workCenters)
        {
            var stationMachines = machineOverviews
                .Where(machineOverview => machineOverview.WorkCenterId == workCenter.Id)
                .ToList();
            var stationMachineIds = stationMachines.Select(machineOverview => machineOverview.MachineId).ToHashSet();

            decimal goodQuantity = 0;
            decimal scrapQuantity = 0;
            foreach (var confirmation in confirmations)
            {
                if (confirmation.WorkCenterId == workCenter.Id)
                {
                    goodQuantity = goodQuantity + confirmation.GoodQuantity;
                    scrapQuantity = scrapQuantity + confirmation.ScrapQuantity;
                }
            }

            // Downtime of a station: minutes in which its first machine was down or offline.
            double downtimeMinutes = 0;
            var firstMachineId = stationMachines.Select(machineOverview => machineOverview.MachineId).FirstOrDefault();
            foreach (var stateRecord in stateRecords)
            {
                var isDowntime = stateRecord.State is MachineState.Down or MachineState.Offline;
                if (isDowntime && stateRecord.MachineId == firstMachineId)
                {
                    downtimeMinutes = downtimeMinutes + stateRecord.MinutesWithin(periodStart, effectiveEnd);
                }
            }

            var runningOperation = runningOperations.FirstOrDefault(running => running.WorkCenterId == workCenter.Id);
            decimal? standardCycleSeconds = null;
            if (runningOperation is not null && runningOperation.BaseQuantity > 0)
            {
                standardCycleSeconds = runningOperation.CycleTimeSeconds / runningOperation.BaseQuantity;
            }
            double? idealCycleSeconds = null;
            if (standardCycleSeconds is { } standardSeconds && standardSeconds > 0)
            {
                idealCycleSeconds = (double)standardSeconds;
            }
            else if (lineTaktSeconds is not null)
            {
                idealCycleSeconds = lineTaktSeconds;
            }

            decimal targetQuantity = 0;
            var targetCycleSeconds = lineTaktSeconds ?? idealCycleSeconds;
            if (targetCycleSeconds is { } cycleSeconds && cycleSeconds > 0)
            {
                targetQuantity = Math.Floor((decimal)(plannedMinutes * 60.0 / cycleSeconds));
            }

            var oee = OverallEquipmentEffectiveness.Calculate(
                plannedMinutes,
                downtimeMinutes,
                idealCycleSeconds,
                goodQuantity,
                scrapQuantity);

            decimal? lastCycleSeconds = null;
            foreach (var machineOverview in stationMachines)
            {
                if (machineOverview.LastCycleTimeSeconds is not null)
                {
                    lastCycleSeconds = machineOverview.LastCycleTimeSeconds;
                    break;
                }
            }

            var openCallCount = 0;
            foreach (var openCall in openCalls)
            {
                var isAtStation = openCall.WorkCenterId == workCenter.Id
                    || (openCall.MachineId is { } callMachineId && stationMachineIds.Contains(callMachineId));
                if (isAtStation)
                {
                    openCallCount = openCallCount + 1;
                }
            }

            stations.Add(new AndonStationDto(
                workCenter.Id,
                workCenter.Code,
                workCenter.Name,
                WorstState(stationMachines),
                stationMachines,
                targetQuantity,
                goodQuantity,
                scrapQuantity,
                Math.Round(downtimeMinutes, 1),
                lastCycleSeconds,
                standardCycleSeconds,
                lineTaktSeconds,
                oee.Availability,
                oee.Performance,
                oee.Quality,
                oee.Oee,
                runningOperation?.Number,
                openCallCount));
        }

        // Line output is what the last station delivered; downtime and OEE are those of the worst station.
        decimal lineTarget = 0;
        decimal lineGood = 0;
        decimal lineScrap = 0;
        double lineDowntime = 0;
        double lineOee = 0;
        if (stations.Count > 0)
        {
            var lastStation = stations[^1];
            lineTarget = lastStation.TargetQuantity;
            lineGood = lastStation.GoodQuantity;
            lineDowntime = stations.Max(station => station.DowntimeMinutes);
            lineOee = stations.Min(station => station.Oee);
            foreach (var station in stations)
            {
                lineScrap = lineScrap + station.ScrapQuantity;
            }
        }

        return new AndonBoardDto(
            line.Id,
            line.Code,
            line.Name,
            line.PlantId,
            shiftName,
            periodStart,
            periodEnd,
            lineTarget,
            lineGood,
            lineScrap,
            lineDowntime,
            lineOee,
            stations,
            openCalls);
    }

    private static MachineState WorstState(IReadOnlyList<MachineOverviewDto> machines)
    {
        if (machines.Count == 0)
        {
            return MachineState.Unknown;
        }
        MachineState[] severityOrder =
        [
            MachineState.Down,
            MachineState.Offline,
            MachineState.Setup,
            MachineState.Idle,
            MachineState.Running,
            MachineState.Unknown,
        ];
        foreach (var state in severityOrder)
        {
            foreach (var machine in machines)
            {
                if (machine.HasConnection && machine.State == state)
                {
                    return state;
                }
            }
        }
        return MachineState.Unknown;
    }

    /// <summary>The running shift of the plant, or the last 8 hours when no shift runs now.</summary>
    private async Task<(string? ShiftName, DateTimeOffset StartUtc, DateTimeOffset EndUtc)> CurrentPeriodAsync(
        Guid plantId,
        string timeZoneId,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken)
    {
        var shifts = await Db.Shifts
            .AsNoTracking()
            .Where(shiftDefinition => shiftDefinition.PlantId == plantId && shiftDefinition.IsActive)
            .ToListAsync(cancellationToken);
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var timeZone))
        {
            timeZone = TimeZoneInfo.Utc;
        }
        var localNow = TimeZoneInfo.ConvertTime(nowUtc, timeZone).DateTime;
        foreach (var shift in shifts)
        {
            var productionDate = shift.GetProductionDate(localNow);
            if (productionDate is null)
            {
                continue;
            }
            var localStart = productionDate.Value.ToDateTime(shift.StartTime);
            var startOffset = timeZone.GetUtcOffset(localStart);
            var startUtc = new DateTimeOffset(localStart, startOffset).ToUniversalTime();
            var endUtc = startUtc + shift.Duration;
            return (shift.Name, startUtc, endUtc);
        }
        return (null, nowUtc.AddHours(-8), nowUtc);
    }

    // ---- escalation rules ----------------------------------------------------------------------

    public async Task<IReadOnlyList<AndonRuleDto>> RulesAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Andon.Read, cancellationToken);
        var rules = await Db.AndonEscalationRules
            .AsNoTracking()
            .OrderBy(andonEscalationRule => andonEscalationRule.Category)
            .ThenBy(andonEscalationRule => andonEscalationRule.Level)
            .ToListAsync(cancellationToken);
        var plantCodes = await data.PlantCodesAsync(cancellationToken);
        var ruleDtos = new List<AndonRuleDto>();
        foreach (var rule in rules)
        {
            ruleDtos.Add(ToRuleDto(rule, plantCodes));
        }
        return ruleDtos;
    }

    public async Task<IReadOnlyList<string>> RoleNamesAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Andon.Read, cancellationToken);
        return await userDirectory.RoleNamesAsync(cancellationToken);
    }

    public async Task<AndonRuleDto> CreateRuleAsync(AndonRuleRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Andon.Configure, cancellationToken);
        await EnsureRoleExistsAsync(request.RoleName, cancellationToken);
        var rule = new AndonEscalationRule(
            request.PlantId,
            request.Category,
            request.Level,
            request.AfterMinutes,
            request.RoleName,
            request.NotifyByEmail);
        if (!request.IsActive)
        {
            rule.Deactivate();
        }
        Db.AndonEscalationRules.Add(rule);
        await Db.SaveChangesAsync(cancellationToken);
        return ToRuleDto(rule, await data.PlantCodesAsync(cancellationToken));
    }

    public async Task<AndonRuleDto> UpdateRuleAsync(
        Guid ruleId,
        AndonRuleRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Andon.Configure, cancellationToken);
        var rule = await Db.AndonEscalationRules.FirstOrDefaultAsync(
            andonEscalationRule => andonEscalationRule.Id == ruleId,
            cancellationToken);
        if (rule is null)
        {
            throw new NotFoundException("Andon escalation rule", ruleId);
        }
        if (rule.Category != request.Category || rule.PlantId != request.PlantId)
        {
            throw new DomainException("The category and plant of a rule cannot change. Create a new rule instead.");
        }
        await EnsureRoleExistsAsync(request.RoleName, cancellationToken);
        rule.Update(request.Level, request.AfterMinutes, request.RoleName, request.NotifyByEmail);
        if (request.IsActive)
        {
            rule.Activate();
        }
        else
        {
            rule.Deactivate();
        }
        await Db.SaveChangesAsync(cancellationToken);
        return ToRuleDto(rule, await data.PlantCodesAsync(cancellationToken));
    }

    // ---- helpers -------------------------------------------------------------------------------

    private async Task EnsureRoleExistsAsync(string roleName, CancellationToken cancellationToken)
    {
        var roleNames = await userDirectory.RoleNamesAsync(cancellationToken);
        var exists = roleNames.Any(existingRole => string.Equals(existingRole, roleName?.Trim(), StringComparison.OrdinalIgnoreCase));
        if (!exists)
        {
            throw new ValidationFailedException("roleName", $"Role '{roleName}' does not exist.");
        }
    }

    private async Task<AndonLocation> ResolveLocationAsync(RaiseAndonRequest request, CancellationToken cancellationToken)
    {
        if (request.MachineId is { } machineId)
        {
            var place = await data.MachinePlaceAsync(machineId, cancellationToken);
            if (place is null)
            {
                throw new ValidationFailedException("machineId", "The machine does not exist.");
            }
            return new AndonLocation(place.PlantId, place.ProductionLineId, place.WorkCenterId, place.MachineId);
        }
        if (request.WorkCenterId is { } workCenterId)
        {
            var workCenterPlace = await (
                from workCenter in Db.WorkCenters
                join productionLine in Db.ProductionLines on workCenter.ProductionLineId equals productionLine.Id
                join productionArea in Db.ProductionAreas on productionLine.ProductionAreaId equals productionArea.Id
                join factory in Db.Factories on productionArea.FactoryId equals factory.Id
                where workCenter.Id == workCenterId
                select new { LineId = productionLine.Id, factory.PlantId })
                .FirstOrDefaultAsync(cancellationToken);
            if (workCenterPlace is null)
            {
                throw new ValidationFailedException("workCenterId", "The work center does not exist.");
            }
            return new AndonLocation(workCenterPlace.PlantId, workCenterPlace.LineId, workCenterId, null);
        }
        if (request.ProductionLineId is { } lineId)
        {
            var linePlant = await (
                from productionLine in Db.ProductionLines
                join productionArea in Db.ProductionAreas on productionLine.ProductionAreaId equals productionArea.Id
                join factory in Db.Factories on productionArea.FactoryId equals factory.Id
                where productionLine.Id == lineId
                select (Guid?)factory.PlantId)
                .FirstOrDefaultAsync(cancellationToken);
            if (linePlant is null)
            {
                throw new ValidationFailedException("productionLineId", "The production line does not exist.");
            }
            return new AndonLocation(linePlant.Value, lineId, null, null);
        }
        if (request.PlantId is { } plantId)
        {
            var plantExists = await Db.Plants.AnyAsync(plant => plant.Id == plantId, cancellationToken);
            if (!plantExists)
            {
                throw new ValidationFailedException("plantId", "The plant does not exist.");
            }
            return new AndonLocation(plantId, null, null, null);
        }
        throw new ValidationFailedException("location", "Give the machine, work center, production line or plant of the call.");
    }

    private async Task<AndonCall> LoadCallAsync(Guid callId, bool tracking, CancellationToken cancellationToken)
    {
        IQueryable<AndonCall> query;
        if (tracking)
        {
            query = Db.AndonCalls;
        }
        else
        {
            query = Db.AndonCalls.AsNoTracking();
        }
        var call = await query.FirstOrDefaultAsync(andonCall => andonCall.Id == callId, cancellationToken);
        if (call is null)
        {
            throw new NotFoundException("Andon call", callId);
        }
        return call;
    }

    private async Task<IReadOnlyList<AndonCallDto>> ToDtosAsync(
        IReadOnlyList<AndonCall> calls,
        CancellationToken cancellationToken)
    {
        var plantCodes = await data.PlantCodesAsync(cancellationToken);
        var lineIds = calls.Where(andonCall => andonCall.ProductionLineId != null).Select(andonCall => andonCall.ProductionLineId!.Value).Distinct().ToList();
        var workCenterIds = calls.Where(andonCall => andonCall.WorkCenterId != null).Select(andonCall => andonCall.WorkCenterId!.Value).Distinct().ToList();
        var machineIds = calls.Where(andonCall => andonCall.MachineId != null).Select(andonCall => andonCall.MachineId!.Value).Distinct().ToList();
        var lineCodes = await Db.ProductionLines
            .AsNoTracking()
            .Where(productionLine => lineIds.Contains(productionLine.Id))
            .ToDictionaryAsync(productionLine => productionLine.Id, productionLine => productionLine.Code, cancellationToken);
        var workCenterCodes = await Db.WorkCenters
            .AsNoTracking()
            .Where(workCenter => workCenterIds.Contains(workCenter.Id))
            .ToDictionaryAsync(workCenter => workCenter.Id, workCenter => workCenter.Code, cancellationToken);
        var machineCodes = await Db.Machines
            .AsNoTracking()
            .Where(machine => machineIds.Contains(machine.Id))
            .ToDictionaryAsync(machine => machine.Id, machine => machine.Code, cancellationToken);
        var now = clock.UtcNow;

        var callDtos = new List<AndonCallDto>();
        foreach (var call in calls)
        {
            string? lineCode = null;
            if (call.ProductionLineId is { } lineId)
            {
                lineCode = lineCodes.GetValueOrDefault(lineId);
            }
            string? workCenterCode = null;
            if (call.WorkCenterId is { } workCenterId)
            {
                workCenterCode = workCenterCodes.GetValueOrDefault(workCenterId);
            }
            string? machineCode = null;
            if (call.MachineId is { } machineId)
            {
                machineCode = machineCodes.GetValueOrDefault(machineId);
            }
            callDtos.Add(new AndonCallDto(
                call.Id,
                call.Number,
                call.PlantId,
                plantCodes.GetValueOrDefault(call.PlantId, "?"),
                call.ProductionLineId,
                lineCode,
                call.WorkCenterId,
                workCenterCode,
                call.MachineId,
                machineCode,
                call.Category,
                call.Source,
                call.Message,
                call.Status,
                call.EscalationLevel,
                call.RaisedBy,
                call.RaisedAtUtc,
                call.AcknowledgedBy,
                call.AcknowledgedAtUtc,
                call.ResolvedBy,
                call.ResolvedAtUtc,
                call.Resolution,
                Math.Round(call.ResponseMinutes(now), 1),
                call.Version));
        }
        return callDtos;
    }

    private static AndonRuleDto ToRuleDto(AndonEscalationRule rule, IReadOnlyDictionary<Guid, string> plantCodes)
    {
        string? plantCode = null;
        if (rule.PlantId is { } plantId)
        {
            plantCode = plantCodes.GetValueOrDefault(plantId);
        }
        return new AndonRuleDto(
            rule.Id,
            rule.PlantId,
            plantCode,
            rule.Category,
            rule.Level,
            rule.AfterMinutes,
            rule.RoleName,
            rule.NotifyByEmail,
            rule.IsActive);
    }
}
