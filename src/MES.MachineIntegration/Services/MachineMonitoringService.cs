using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Common;
using MES.Domain.Machines;
using MES.Domain.Production;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MES.MachineIntegration.Services;

public interface IMachineMonitoringService
{
    /// <summary>All machines with a connection or a status, for the live monitor.</summary>
    Task<IReadOnlyList<MachineOverviewDto>> OverviewAsync(
        Guid? plantId,
        Guid? productionLineId,
        CancellationToken cancellationToken = default);

    Task<MachineDetailDto> MachineAsync(Guid machineId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TagHistoryPointDto>> TagHistoryAsync(
        Guid tagId,
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        int maximumPoints,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MachineAlarmDto>> AlarmsAsync(AlarmFilter filter, CancellationToken cancellationToken = default);
    Task<MachineAlarmDto> AcknowledgeAlarmAsync(Guid alarmId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MachineEventDto>> EventsAsync(
        Guid? machineId,
        MachineEventKind? kind,
        int take,
        CancellationToken cancellationToken = default);

    /// <summary>Queues a value for a writable tag. The gateway writes it within the command lifetime or it expires.</summary>
    Task<WriteCommandDto> WriteTagAsync(Guid tagId, WriteTagRequest request, CancellationToken cancellationToken = default);
}

internal sealed class MachineMonitoringService(
    MachineData data,
    IMachineHistoryArchive archive,
    ICurrentUser currentUser,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock,
    IOptions<MachineIntegrationOptions> options,
    ILiveUpdatePublisher liveUpdates) : IMachineMonitoringService
{
    private IApplicationDbContext Db => data.Db;

    public async Task<IReadOnlyList<MachineOverviewDto>> OverviewAsync(
        Guid? plantId,
        Guid? productionLineId,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Read, cancellationToken);
        var connectedMachineIds = await Db.MachineConnections
            .AsNoTracking()
            .Select(machineConnection => machineConnection.MachineId)
            .Distinct()
            .ToListAsync(cancellationToken);
        var statusMachineIds = await Db.MachineStatuses
            .AsNoTracking()
            .Select(machineStatus => machineStatus.Id)
            .ToListAsync(cancellationToken);
        var machineIds = connectedMachineIds.Union(statusMachineIds).ToList();
        var places = await data.MachinePlacesAsync(machineIds, cancellationToken);
        var selectedPlaces = new List<MachinePlace>();
        foreach (var place in places.Values)
        {
            if (plantId is not null && place.PlantId != plantId)
            {
                continue;
            }
            if (productionLineId is not null && place.ProductionLineId != productionLineId)
            {
                continue;
            }
            selectedPlaces.Add(place);
        }
        return await BuildOverviewsAsync(selectedPlaces, connectedMachineIds.ToHashSet(), cancellationToken);
    }

    internal async Task<IReadOnlyList<MachineOverviewDto>> BuildOverviewsAsync(
        IReadOnlyList<MachinePlace> places,
        HashSet<Guid> machinesWithConnection,
        CancellationToken cancellationToken)
    {
        var machineIds = places.Select(machinePlace => machinePlace.MachineId).ToList();
        var statuses = await Db.MachineStatuses
            .AsNoTracking()
            .Where(machineStatus => machineIds.Contains(machineStatus.Id))
            .ToDictionaryAsync(machineStatus => machineStatus.Id, cancellationToken);
        var activeAlarms = await Db.MachineAlarms
            .AsNoTracking()
            .Where(machineAlarm => machineIds.Contains(machineAlarm.MachineId) && machineAlarm.ClearedAtUtc == null)
            .Select(machineAlarm => new { machineAlarm.MachineId, machineAlarm.Severity })
            .ToListAsync(cancellationToken);
        var lastData = await Db.ConnectionStatuses
            .AsNoTracking()
            .Where(connectionStatus => machineIds.Contains(connectionStatus.MachineId))
            .GroupBy(connectionStatus => connectionStatus.MachineId)
            .Select(group => new { MachineId = group.Key, LastDataAtUtc = group.Max(connectionStatus => connectionStatus.LastDataAtUtc) })
            .ToDictionaryAsync(entry => entry.MachineId, entry => entry.LastDataAtUtc, cancellationToken);
        var runningOperations = await RunningOperationsAsync(machineIds, cancellationToken);

        var overviews = new List<MachineOverviewDto>();
        foreach (var place in places.OrderBy(machinePlace => machinePlace.Code))
        {
            var status = statuses.GetValueOrDefault(place.MachineId);
            var alarmsOfMachine = activeAlarms.Where(alarm => alarm.MachineId == place.MachineId).ToList();
            AlarmSeverity? highestSeverity = null;
            foreach (var alarm in alarmsOfMachine)
            {
                if (highestSeverity is null || alarm.Severity > highestSeverity)
                {
                    highestSeverity = alarm.Severity;
                }
            }
            string? runningOrderNumber = null;
            int? runningOperationNumber = null;
            if (runningOperations.TryGetValue(place.MachineId, out var running))
            {
                runningOrderNumber = running.OrderNumber;
                runningOperationNumber = running.OperationNumber;
            }
            overviews.Add(new MachineOverviewDto(
                place.MachineId,
                place.Code,
                place.Name,
                place.WorkCenterId,
                place.WorkCenterCode,
                place.PlantId,
                place.ProductionLineId,
                status?.State ?? MachineState.Unknown,
                status?.StateSinceUtc,
                status?.IsConnected ?? false,
                machinesWithConnection.Contains(place.MachineId),
                status?.LastCycleTimeSeconds,
                alarmsOfMachine.Count,
                highestSeverity,
                runningOrderNumber,
                runningOperationNumber,
                lastData.GetValueOrDefault(place.MachineId)));
        }
        return overviews;
    }

    /// <summary>The running operation per machine (order number and operation number).</summary>
    internal async Task<Dictionary<Guid, (string OrderNumber, int OperationNumber)>> RunningOperationsAsync(
        IReadOnlyCollection<Guid> machineIds,
        CancellationToken cancellationToken)
    {
        var runningRows = await (
            from productionOrder in Db.ProductionOrders.AsNoTracking()
            from orderOperation in productionOrder.Operations
            where orderOperation.Status == OperationStatus.Running
                && orderOperation.AssignedMachineId != null
                && machineIds.Contains(orderOperation.AssignedMachineId.Value)
            select new
            {
                MachineId = orderOperation.AssignedMachineId!.Value,
                productionOrder.Number,
                orderOperation.OperationNumber
            }).ToListAsync(cancellationToken);
        var runningByMachine = new Dictionary<Guid, (string OrderNumber, int OperationNumber)>();
        foreach (var row in runningRows)
        {
            runningByMachine[row.MachineId] = (row.Number, row.OperationNumber);
        }
        return runningByMachine;
    }

    public async Task<MachineDetailDto> MachineAsync(Guid machineId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Read, cancellationToken);
        var place = await data.MachinePlaceAsync(machineId, cancellationToken);
        if (place is null)
        {
            throw new NotFoundException("Machine", machineId);
        }
        var connections = await data
            .ConnectionsWithDetails(tracking: false)
            .Where(machineConnection => machineConnection.MachineId == machineId)
            .OrderBy(machineConnection => machineConnection.Code)
            .ToListAsync(cancellationToken);
        var overviews = await BuildOverviewsAsync(
            [place],
            connections.Select(machineConnection => machineConnection.MachineId).ToHashSet(),
            cancellationToken);
        var summaries = await ConnectionSummaries.BuildAsync(data, connections, cancellationToken);

        var snapshots = await Db.TagSnapshots
            .AsNoTracking()
            .Where(tagSnapshot => tagSnapshot.MachineId == machineId)
            .ToDictionaryAsync(tagSnapshot => tagSnapshot.Id, cancellationToken);
        var values = new List<TagValueDto>();
        foreach (var connection in connections)
        {
            foreach (var tag in connection.Tags.OrderBy(machineTag => machineTag.Code))
            {
                var snapshot = snapshots.GetValueOrDefault(tag.Id);
                values.Add(new TagValueDto(
                    tag.Id,
                    connection.Id,
                    tag.Code,
                    tag.Name,
                    snapshot?.Value,
                    snapshot?.NumericValue,
                    snapshot?.Quality,
                    snapshot?.SourceTimestampUtc,
                    tag.EngineeringUnit,
                    tag.Role,
                    tag.IsWritable && tag.IsEnabled && connection.IsEnabled,
                    tag.IsHistorized));
            }
        }

        var activeAlarms = await AlarmsAsync(new AlarmFilter(machineId, true, 100), cancellationToken);
        var recentEvents = await EventsAsync(machineId, null, 50, cancellationToken);

        var now = clock.UtcNow;
        var since = now.AddHours(-24);
        var stateRecords = await Db.MachineStateRecords
            .AsNoTracking()
            .Where(machineStateRecord => machineStateRecord.MachineId == machineId
                && (machineStateRecord.EndUtc == null || machineStateRecord.EndUtc > since))
            .OrderByDescending(machineStateRecord => machineStateRecord.StartUtc)
            .Take(200)
            .ToListAsync(cancellationToken);
        var stateHistory = new List<StatePeriodDto>();
        foreach (var stateRecord in stateRecords)
        {
            stateHistory.Add(new StatePeriodDto(
                stateRecord.State,
                stateRecord.StartUtc,
                stateRecord.EndUtc,
                Math.Round(stateRecord.MinutesWithin(since, now), 1)));
        }

        var tagCodes = connections
            .SelectMany(machineConnection => machineConnection.Tags)
            .ToDictionary(machineTag => machineTag.Id, machineTag => machineTag.Code);
        var writeCommands = await Db.TagWriteCommands
            .AsNoTracking()
            .Where(tagWriteCommand => tagWriteCommand.MachineId == machineId)
            .OrderByDescending(tagWriteCommand => tagWriteCommand.RequestedAtUtc)
            .Take(20)
            .ToListAsync(cancellationToken);
        var recentWrites = new List<WriteCommandDto>();
        foreach (var command in writeCommands)
        {
            recentWrites.Add(ToWriteCommandDto(command, tagCodes.GetValueOrDefault(command.TagId, "?")));
        }

        return new MachineDetailDto(
            overviews[0],
            summaries,
            values,
            activeAlarms,
            recentEvents,
            stateHistory,
            recentWrites);
    }

    public async Task<IReadOnlyList<TagHistoryPointDto>> TagHistoryAsync(
        Guid tagId,
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        int maximumPoints,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Read, cancellationToken);
        if (toUtc <= fromUtc)
        {
            throw new ValidationFailedException("to", "The end must be after the start.");
        }
        var boundedPoints = Math.Clamp(maximumPoints, 1, 10_000);
        var samples = await Db.TagSamples
            .AsNoTracking()
            .Where(tagSample => tagSample.TagId == tagId
                && tagSample.TimestampUtc >= fromUtc
                && tagSample.TimestampUtc <= toUtc)
            .OrderByDescending(tagSample => tagSample.TimestampUtc)
            .Take(boundedPoints)
            .ToListAsync(cancellationToken);
        var points = new List<TagHistoryPointDto>();
        foreach (var sample in samples)
        {
            points.Add(new TagHistoryPointDto(sample.TimestampUtc, sample.Value, sample.NumericValue, sample.Quality));
        }

        // Older values live in the historical database (ODS) once they have been archived.
        var oldestLiveTimestamp = samples.Count > 0 ? samples[^1].TimestampUtc : toUtc;
        var needsArchive = archive.IsConfigured && points.Count < boundedPoints && fromUtc < oldestLiveTimestamp;
        if (needsArchive && currentUser.TenantId is { } tenantId)
        {
            var archivedSamples = await archive.TagHistoryAsync(
                tenantId,
                tagId,
                fromUtc,
                oldestLiveTimestamp,
                boundedPoints - points.Count,
                cancellationToken);
            var liveIds = samples.Select(sample => sample.Id).ToHashSet();
            foreach (var archivedSample in archivedSamples)
            {
                if (liveIds.Contains(archivedSample.Id))
                {
                    continue;
                }
                var quality = Enum.Parse<TagQuality>(archivedSample.Quality);
                points.Add(new TagHistoryPointDto(
                    archivedSample.TimestampUtc,
                    archivedSample.Value,
                    archivedSample.NumericValue,
                    quality));
            }
        }
        points.Sort((left, right) => left.TimestampUtc.CompareTo(right.TimestampUtc));
        return points;
    }

    public async Task<IReadOnlyList<MachineAlarmDto>> AlarmsAsync(
        AlarmFilter filter,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Read, cancellationToken);
        var query = Db.MachineAlarms.AsNoTracking();
        if (filter.MachineId is not null)
        {
            query = query.Where(machineAlarm => machineAlarm.MachineId == filter.MachineId);
        }
        if (filter.ActiveOnly)
        {
            query = query.Where(machineAlarm => machineAlarm.ClearedAtUtc == null);
        }
        var alarms = await query
            .OrderByDescending(machineAlarm => machineAlarm.RaisedAtUtc)
            .Take(Math.Clamp(filter.Take, 1, 1000))
            .ToListAsync(cancellationToken);
        var machineIds = alarms.Select(machineAlarm => machineAlarm.MachineId).Distinct().ToList();
        var machineCodes = await Db.Machines
            .AsNoTracking()
            .Where(machine => machineIds.Contains(machine.Id))
            .ToDictionaryAsync(machine => machine.Id, machine => machine.Code, cancellationToken);
        var alarmDtos = new List<MachineAlarmDto>();
        foreach (var alarm in alarms)
        {
            alarmDtos.Add(ToAlarmDto(alarm, machineCodes.GetValueOrDefault(alarm.MachineId, "?")));
        }
        return alarmDtos;
    }

    public async Task<MachineAlarmDto> AcknowledgeAlarmAsync(Guid alarmId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Operate, cancellationToken);
        var alarm = await Db.MachineAlarms.FirstOrDefaultAsync(machineAlarm => machineAlarm.Id == alarmId, cancellationToken);
        if (alarm is null)
        {
            throw new NotFoundException("Machine alarm", alarmId);
        }
        alarm.Acknowledge(guard.ActorName, clock.UtcNow);
        audit.Record(
            AuditAction.Updated,
            nameof(MachineAlarm),
            alarm.Id.ToString(),
            $"Alarm {alarm.Code} acknowledged");
        await Db.SaveChangesAsync(cancellationToken);
        await liveUpdates.AlarmChangedAsync(alarm.MachineId, alarm.Id, cancellationToken);
        var machineCode = await Db.Machines
            .AsNoTracking()
            .Where(machine => machine.Id == alarm.MachineId)
            .Select(machine => machine.Code)
            .FirstOrDefaultAsync(cancellationToken);
        return ToAlarmDto(alarm, machineCode ?? "?");
    }

    public async Task<IReadOnlyList<MachineEventDto>> EventsAsync(
        Guid? machineId,
        MachineEventKind? kind,
        int take,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Read, cancellationToken);
        var query = Db.MachineEvents.AsNoTracking();
        if (machineId is not null)
        {
            query = query.Where(machineEvent => machineEvent.MachineId == machineId);
        }
        if (kind is not null)
        {
            query = query.Where(machineEvent => machineEvent.Kind == kind);
        }
        var events = await query
            .OrderByDescending(machineEvent => machineEvent.OccurredAtUtc)
            .Take(Math.Clamp(take, 1, 1000))
            .ToListAsync(cancellationToken);
        var machineIds = events.Select(machineEvent => machineEvent.MachineId).Distinct().ToList();
        var machineCodes = await Db.Machines
            .AsNoTracking()
            .Where(machine => machineIds.Contains(machine.Id))
            .ToDictionaryAsync(machine => machine.Id, machine => machine.Code, cancellationToken);
        var eventDtos = new List<MachineEventDto>();
        foreach (var machineEvent in events)
        {
            eventDtos.Add(new MachineEventDto(
                machineEvent.Id,
                machineEvent.MachineId,
                machineCodes.GetValueOrDefault(machineEvent.MachineId, "?"),
                machineEvent.Kind,
                machineEvent.Message,
                machineEvent.OccurredAtUtc));
        }
        return eventDtos;
    }

    public async Task<WriteCommandDto> WriteTagAsync(
        Guid tagId,
        WriteTagRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Operate, cancellationToken);
        var connection = await data
            .ConnectionsWithDetails(tracking: false)
            .FirstOrDefaultAsync(
                machineConnection => machineConnection.Tags.Any(machineTag => machineTag.Id == tagId),
                cancellationToken);
        if (connection is null)
        {
            throw new NotFoundException("Tag", tagId);
        }
        var tag = connection.GetTag(tagId);
        if (!tag.IsWritable)
        {
            throw new DomainException($"Tag {tag.Code} is read-only.");
        }
        if (!tag.IsEnabled || !connection.IsEnabled)
        {
            throw new DomainException($"Tag {tag.Code} or its connection is disabled.");
        }
        var value = Guard.Required(request.Value, "Value", 1000);
        var isNumericType = tag.DataType is not (TagDataType.String or TagDataType.Boolean);
        if (isNumericType && SignalProcessing.ParseNumber(value) is null)
        {
            throw new DomainException($"Tag {tag.Code} needs a number.");
        }
        var command = new TagWriteCommand(
            connection.EdgeGatewayId,
            connection.Id,
            connection.MachineId,
            tag.Id,
            value,
            Guard.Required(request.Reason, "Reason", 500),
            guard.ActorName,
            clock.UtcNow,
            TimeSpan.FromSeconds(options.Value.WriteCommandLifetimeSeconds));
        Db.TagWriteCommands.Add(command);
        Db.MachineEvents.Add(new MachineEvent(
            connection.MachineId,
            connection.Id,
            MachineEventKind.Write,
            $"{guard.ActorName} requested to write '{value}' to {tag.Code}: {command.Reason}",
            clock.UtcNow));
        audit.Record(
            AuditAction.Created,
            nameof(TagWriteCommand),
            command.Id.ToString(),
            $"Write of '{value}' to tag {tag.Code} of connection {connection.Code} requested: {command.Reason}");
        await Db.SaveChangesAsync(cancellationToken);
        return ToWriteCommandDto(command, tag.Code);
    }

    private static MachineAlarmDto ToAlarmDto(MachineAlarm alarm, string machineCode)
    {
        return new MachineAlarmDto(
            alarm.Id,
            alarm.MachineId,
            machineCode,
            alarm.Code,
            alarm.Message,
            alarm.Severity,
            alarm.TriggerValue,
            alarm.RaisedAtUtc,
            alarm.ClearedAtUtc,
            alarm.AcknowledgedAtUtc,
            alarm.AcknowledgedBy,
            alarm.AndonCallId);
    }

    private static WriteCommandDto ToWriteCommandDto(TagWriteCommand command, string tagCode)
    {
        return new WriteCommandDto(
            command.Id,
            command.TagId,
            tagCode,
            command.Value,
            command.Reason,
            command.Status,
            command.RequestedBy,
            command.RequestedAtUtc,
            command.CompletedAtUtc,
            command.Error);
    }
}
