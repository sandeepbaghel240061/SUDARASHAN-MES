using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Machines;
using MES.MachineIntegration.Edge;
using MES.MachineIntegration.Integrator;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MES.MachineIntegration.Services;

/// <summary>The gateway making a request, after its key was verified.</summary>
public sealed record AuthenticatedGateway(Guid GatewayId, Guid TenantId, string Code);

public interface IEdgeGatewayAuthenticator
{
    /// <summary>Checks a gateway key across tenants. Returns null when the key is unknown, wrong or the gateway is disabled.</summary>
    Task<AuthenticatedGateway?> AuthenticateAsync(string? key, CancellationToken cancellationToken = default);
}

public interface IEdgeSyncService
{
    Task<EdgeConfigurationDocument> GetConfigurationAsync(Guid gatewayId, CancellationToken cancellationToken = default);
    Task<EdgeUploadResponse> ProcessUploadAsync(Guid gatewayId, EdgeUpload upload, CancellationToken cancellationToken = default);
}

internal sealed class EdgeGatewayAuthenticator(IApplicationDbContext dbContext) : IEdgeGatewayAuthenticator
{
    public async Task<AuthenticatedGateway?> AuthenticateAsync(string? key, CancellationToken cancellationToken = default)
    {
        if (!GatewayKeys.TryGetGatewayId(key, out var gatewayId))
        {
            return null;
        }
        // The tenant is not known before the gateway is identified, so the tenant filter is bypassed for this lookup.
        var gateway = await dbContext.EdgeGateways
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(edgeGateway => edgeGateway.Id == gatewayId && !edgeGateway.IsDeleted)
            .Select(edgeGateway => new { edgeGateway.Id, edgeGateway.TenantId, edgeGateway.Code, edgeGateway.KeyHash, edgeGateway.IsEnabled })
            .FirstOrDefaultAsync(cancellationToken);
        if (gateway is null || !gateway.IsEnabled)
        {
            return null;
        }
        if (!GatewayKeys.Matches(key!, gateway.KeyHash))
        {
            return null;
        }
        return new AuthenticatedGateway(gateway.Id, gateway.TenantId, gateway.Code);
    }
}

/// <summary>
/// Server side of the gateway protocol: hands out the configuration, and processes uploads. An upload is processed
/// in one transaction: gateway health, connection states, tag values (latest value, history), machine state from the
/// state signals, production counts reported on the running operation, alarms (raise and clear, with Andon calls) and
/// handshakes (answered with a write command). Uploads are idempotent by batch id, so a gateway can safely retry.
/// </summary>
internal sealed class EdgeSyncService(
    MachineData data,
    MachineProductionReporter productionReporter,
    AndonEscalator andonEscalator,
    ActionTriggerService actionTriggers,
    EdgeIntegratorSync integratorSync,
    IClock clock,
    IOptions<MachineIntegrationOptions> options,
    ILiveUpdatePublisher liveUpdates,
    ILogger<EdgeSyncService> logger) : IEdgeSyncService
{
    private IApplicationDbContext Db => data.Db;

    public async Task<EdgeConfigurationDocument> GetConfigurationAsync(
        Guid gatewayId,
        CancellationToken cancellationToken = default)
    {
        var gateway = await Db.EdgeGateways.AsNoTracking().FirstOrDefaultAsync(
            edgeGateway => edgeGateway.Id == gatewayId,
            cancellationToken);
        if (gateway is null)
        {
            throw new NotFoundException("Edge gateway", gatewayId);
        }
        var connections = await data
            .ConnectionsWithDetails(tracking: false)
            .Where(machineConnection => machineConnection.EdgeGatewayId == gatewayId && machineConnection.IsEnabled)
            .OrderBy(machineConnection => machineConnection.Code)
            .ToListAsync(cancellationToken);
        var machineIds = connections.Select(machineConnection => machineConnection.MachineId).Distinct().ToList();
        var machineCodes = await Db.Machines
            .AsNoTracking()
            .Where(machine => machineIds.Contains(machine.Id))
            .ToDictionaryAsync(machine => machine.Id, machine => machine.Code, cancellationToken);

        var connectionDefinitions = new List<EdgeConnectionDefinition>();
        foreach (var connection in connections)
        {
            var urgentTagIds = new HashSet<Guid>();
            foreach (var handshake in connection.Handshakes)
            {
                if (handshake.IsEnabled)
                {
                    urgentTagIds.Add(handshake.TriggerTagId);
                }
            }
            var tagDefinitions = new List<EdgeTagDefinition>();
            foreach (var tag in connection.Tags)
            {
                if (!tag.IsEnabled)
                {
                    continue;
                }
                tagDefinitions.Add(new EdgeTagDefinition(
                    tag.Id,
                    tag.Code,
                    tag.Address,
                    tag.DataType,
                    tag.Access,
                    tag.ScaleFactor,
                    tag.Offset,
                    tag.Deadband,
                    urgentTagIds.Contains(tag.Id),
                    tag.PointGroup));
            }
            connectionDefinitions.Add(new EdgeConnectionDefinition(
                connection.Id,
                connection.MachineId,
                connection.Code,
                machineCodes.GetValueOrDefault(connection.MachineId, "?"),
                connection.Protocol,
                connection.Endpoint,
                connection.Port,
                connection.OptionsJson,
                connection.PollingIntervalMilliseconds,
                connection.TimeoutMilliseconds,
                connection.ReconnectMinimumSeconds,
                connection.ReconnectMaximumSeconds,
                tagDefinitions));
        }

        IReadOnlyList<EdgeActionGroupDefinition> actionGroupDefinitions = [];
        if (gateway.IntegratorMode == IntegratorExecutionMode.Edge)
        {
            actionGroupDefinitions = await integratorSync.BuildDefinitionsAsync(gatewayId, connections, cancellationToken);
        }

        var settings = options.Value;
        return new EdgeConfigurationDocument(
            gateway.Id,
            gateway.Code,
            gateway.IsEnabled,
            gateway.ConfigurationVersion,
            settings.AllowSimulatedMachines,
            new EdgeTransferSettings(
                settings.UploadIntervalMilliseconds,
                settings.MaximumSamplesPerUpload,
                settings.ConfigurationCheckSeconds),
            connectionDefinitions,
            gateway.IntegratorMode,
            actionGroupDefinitions);
    }

    public async Task<EdgeUploadResponse> ProcessUploadAsync(
        Guid gatewayId,
        EdgeUpload upload,
        CancellationToken cancellationToken = default)
    {
        var gateway = await Db.EdgeGateways.AsNoTracking().FirstOrDefaultAsync(
            edgeGateway => edgeGateway.Id == gatewayId,
            cancellationToken);
        if (gateway is null)
        {
            throw new NotFoundException("Edge gateway", gatewayId);
        }
        if (upload.Samples.Count > options.Value.MaximumSamplesPerUpload * 2)
        {
            throw new ValidationFailedException("samples", "Too many samples in one upload.");
        }

        var now = clock.UtcNow;
        var changedMachines = new HashSet<Guid>();
        var changedAlarms = new List<(Guid MachineId, Guid AlarmId)>();
        var raisedAndonCalls = new List<Guid>();

        var alreadyProcessed = await Db.EdgeBatchReceipts.AnyAsync(
            edgeBatchReceipt => edgeBatchReceipt.EdgeGatewayId == gatewayId && edgeBatchReceipt.BatchId == upload.BatchId,
            cancellationToken);

        await Db.InTransactionAsync(
            async () =>
            {
                await RecordGatewayContactAsync(gatewayId, upload, now, cancellationToken);
                await CompleteCommandsAsync(gatewayId, upload.CommandResults, now, cancellationToken);
                if (upload.ActionRuns is { Count: > 0 } actionRuns)
                {
                    await integratorSync.RecordRunReportsAsync(gatewayId, actionRuns, cancellationToken);
                }
                if (!alreadyProcessed)
                {
                    var batch = new UploadContext(gatewayId, now, changedMachines, changedAlarms, raisedAndonCalls);
                    await LoadContextAsync(batch, cancellationToken);
                    await ApplyConnectionReportsAsync(batch, upload.Connections, cancellationToken);
                    await ApplySamplesAsync(batch, upload.Samples, cancellationToken);
                    await ReportProductionAsync(batch, cancellationToken);
                    Db.EdgeBatchReceipts.Add(new EdgeBatchReceipt(gatewayId, upload.BatchId, upload.Samples.Count, now));
                }
                await Db.SaveChangesAsync(cancellationToken);
            },
            cancellationToken);

        var writeCommands = await TakeWriteCommandsAsync(gatewayId, now, cancellationToken);
        await PublishLiveUpdatesAsync(changedMachines, changedAlarms, raisedAndonCalls, cancellationToken);
        var forwardedResults = await integratorSync.RunForwardedActionsAsync(
            gatewayId,
            upload.ForwardedActions ?? [],
            cancellationToken);
        return new EdgeUploadResponse(alreadyProcessed, gateway.ConfigurationVersion, writeCommands, forwardedResults);
    }

    // ---- gateway health and write commands -----------------------------------------------------

    private async Task RecordGatewayContactAsync(
        Guid gatewayId,
        EdgeUpload upload,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var status = await Db.EdgeGatewayStatuses.FirstOrDefaultAsync(
            edgeGatewayStatus => edgeGatewayStatus.Id == gatewayId,
            cancellationToken);
        if (status is null)
        {
            status = new EdgeGatewayStatus(gatewayId);
            Db.EdgeGatewayStatuses.Add(status);
        }
        status.RecordContact(
            now,
            upload.AgentVersion,
            upload.HostName,
            upload.ConfigurationVersion,
            upload.BufferedSampleCount,
            upload.DroppedSampleCount,
            upload.OldestBufferedSampleUtc);
    }

    private async Task CompleteCommandsAsync(
        Guid gatewayId,
        IReadOnlyList<EdgeCommandResult> results,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        if (results.Count == 0)
        {
            return;
        }
        var commandIds = results.Select(result => result.CommandId).ToList();
        var commands = await Db.TagWriteCommands
            .Where(tagWriteCommand => tagWriteCommand.EdgeGatewayId == gatewayId && commandIds.Contains(tagWriteCommand.Id))
            .ToDictionaryAsync(tagWriteCommand => tagWriteCommand.Id, cancellationToken);
        foreach (var result in results)
        {
            if (!commands.TryGetValue(result.CommandId, out var command))
            {
                continue;
            }
            command.Complete(result.Succeeded, result.Error, result.AtUtc);
            string outcome;
            if (result.Succeeded)
            {
                outcome = "written";
            }
            else
            {
                outcome = "failed: " + result.Error;
            }
            Db.MachineEvents.Add(new MachineEvent(
                command.MachineId,
                command.ConnectionId,
                MachineEventKind.Write,
                $"Write of '{command.Value}' ({command.Reason}) {outcome}",
                result.AtUtc));
        }
    }

    private async Task<IReadOnlyList<EdgeWriteCommand>> TakeWriteCommandsAsync(
        Guid gatewayId,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var openCommands = await Db.TagWriteCommands
            .Where(tagWriteCommand => tagWriteCommand.EdgeGatewayId == gatewayId
                && (tagWriteCommand.Status == WriteCommandStatus.Pending || tagWriteCommand.Status == WriteCommandStatus.Sent))
            .OrderBy(tagWriteCommand => tagWriteCommand.RequestedAtUtc)
            .ToListAsync(cancellationToken);
        var commandsToSend = new List<EdgeWriteCommand>();
        foreach (var command in openCommands)
        {
            if (command.ExpireIfDue(now))
            {
                continue;
            }
            // Commands already sent are sent again until the gateway reports a result: the gateway ignores
            // command ids it has already executed, so a lost response does not lose the command.
            command.MarkSent(now);
            commandsToSend.Add(new EdgeWriteCommand(
                command.Id,
                command.ConnectionId,
                command.TagId,
                command.Value,
                command.ExpiresAtUtc));
        }
        await Db.SaveChangesAsync(cancellationToken);
        return commandsToSend;
    }

    // ---- connection states, samples, production --------------------------------------------------

    /// <summary>Everything loaded once per upload.</summary>
    private sealed class UploadContext(
        Guid gatewayId,
        DateTimeOffset now,
        HashSet<Guid> changedMachines,
        List<(Guid MachineId, Guid AlarmId)> changedAlarms,
        List<Guid> raisedAndonCalls)
    {
        public Guid GatewayId { get; } = gatewayId;
        public DateTimeOffset Now { get; } = now;
        public HashSet<Guid> ChangedMachines { get; } = changedMachines;
        public List<(Guid MachineId, Guid AlarmId)> ChangedAlarms { get; } = changedAlarms;
        public List<Guid> RaisedAndonCalls { get; } = raisedAndonCalls;

        public Dictionary<Guid, MachineConnection> ConnectionById { get; } = [];
        public Dictionary<Guid, (MachineTag Tag, MachineConnection Connection)> TagById { get; } = [];
        public Dictionary<Guid, ConnectionStatus> ConnectionStatusById { get; } = [];
        public Dictionary<Guid, MachineStatus> MachineStatusById { get; } = [];
        public Dictionary<Guid, MachineStateRecord> OpenStateRecordByMachine { get; } = [];
        public Dictionary<Guid, TagSnapshot> SnapshotById { get; } = [];
        public Dictionary<Guid, MachineAlarm> ActiveAlarmByRule { get; } = [];
        public Dictionary<Guid, MachinePlace> PlaceByMachine { get; set; } = [];
        public Dictionary<Guid, (decimal Good, decimal Scrap)> CountsByMachine { get; } = [];
        public List<AndonEscalationRule>? AndonRules { get; set; }

        /// <summary>Action groups that run on point change, by the id of each of their trigger points.</summary>
        public Dictionary<Guid, List<ActionGroup>> ActionGroupsByTriggerTag { get; } = [];
        public Dictionary<Guid, ActionGroupState> ActionGroupStateById { get; } = [];
        public PointIndex? PointIndex { get; set; }
    }

    private async Task LoadContextAsync(UploadContext batch, CancellationToken cancellationToken)
    {
        var connections = await data
            .ConnectionsWithDetails(tracking: false)
            .Where(machineConnection => machineConnection.EdgeGatewayId == batch.GatewayId)
            .ToListAsync(cancellationToken);
        foreach (var connection in connections)
        {
            batch.ConnectionById[connection.Id] = connection;
            foreach (var tag in connection.Tags)
            {
                batch.TagById[tag.Id] = (tag, connection);
            }
        }
        var connectionIds = batch.ConnectionById.Keys.ToList();
        var machineIds = connections.Select(machineConnection => machineConnection.MachineId).Distinct().ToList();
        var tagIds = batch.TagById.Keys.ToList();
        var alarmRuleIds = connections
            .SelectMany(machineConnection => machineConnection.AlarmRules)
            .Select(alarmRule => alarmRule.Id)
            .ToList();

        var connectionStatuses = await Db.ConnectionStatuses
            .Where(connectionStatus => connectionIds.Contains(connectionStatus.Id))
            .ToListAsync(cancellationToken);
        foreach (var connectionStatus in connectionStatuses)
        {
            batch.ConnectionStatusById[connectionStatus.Id] = connectionStatus;
        }
        var machineStatuses = await Db.MachineStatuses
            .Where(machineStatus => machineIds.Contains(machineStatus.Id))
            .ToListAsync(cancellationToken);
        foreach (var machineStatus in machineStatuses)
        {
            batch.MachineStatusById[machineStatus.Id] = machineStatus;
        }
        var openStateRecords = await Db.MachineStateRecords
            .Where(machineStateRecord => machineIds.Contains(machineStateRecord.MachineId) && machineStateRecord.EndUtc == null)
            .ToListAsync(cancellationToken);
        foreach (var stateRecord in openStateRecords)
        {
            batch.OpenStateRecordByMachine[stateRecord.MachineId] = stateRecord;
        }
        var snapshots = await Db.TagSnapshots
            .Where(tagSnapshot => tagIds.Contains(tagSnapshot.Id))
            .ToListAsync(cancellationToken);
        foreach (var snapshot in snapshots)
        {
            batch.SnapshotById[snapshot.Id] = snapshot;
        }
        var activeAlarms = await Db.MachineAlarms
            .Where(machineAlarm => alarmRuleIds.Contains(machineAlarm.AlarmRuleId) && machineAlarm.ClearedAtUtc == null)
            .ToListAsync(cancellationToken);
        foreach (var activeAlarm in activeAlarms)
        {
            batch.ActiveAlarmByRule[activeAlarm.AlarmRuleId] = activeAlarm;
        }
        batch.PlaceByMachine = await data.MachinePlacesAsync(machineIds, cancellationToken);
        await LoadActionGroupsAsync(batch, connections, cancellationToken);
    }

    /// <summary>Loads the action groups of the gateway that react to a change of one of their points.</summary>
    private async Task LoadActionGroupsAsync(
        UploadContext batch,
        IReadOnlyList<MachineConnection> connections,
        CancellationToken cancellationToken)
    {
        var runsOnEdge = await Db.EdgeGateways.AnyAsync(
            edgeGateway => edgeGateway.Id == batch.GatewayId
                && edgeGateway.IntegratorMode == IntegratorExecutionMode.Edge,
            cancellationToken);
        if (runsOnEdge)
        {
            // The gateway evaluates point-change triggers itself, next to the machines.
            return;
        }
        var groups = await Db.ActionGroups
            .AsNoTracking()
            .Include(actionGroup => actionGroup.Points)
            .Include(actionGroup => actionGroup.Actions)
            .AsSplitQuery()
            .Where(actionGroup => actionGroup.EdgeGatewayId == batch.GatewayId
                && actionGroup.IsEnabled
                && actionGroup.ExecuteOnPointChange)
            .ToListAsync(cancellationToken);
        if (groups.Count == 0)
        {
            return;
        }
        batch.PointIndex = new PointIndex(connections);
        foreach (var group in groups)
        {
            foreach (var point in group.Points)
            {
                if (!point.IsTrigger)
                {
                    continue;
                }
                if (!batch.ActionGroupsByTriggerTag.TryGetValue(point.TagId, out var groupsOfTag))
                {
                    groupsOfTag = [];
                    batch.ActionGroupsByTriggerTag[point.TagId] = groupsOfTag;
                }
                groupsOfTag.Add(group);
            }
        }
        var groupIds = groups.Select(actionGroup => actionGroup.Id).ToList();
        var states = await Db.ActionGroupStates
            .Where(actionGroupState => groupIds.Contains(actionGroupState.Id))
            .ToListAsync(cancellationToken);
        foreach (var state in states)
        {
            batch.ActionGroupStateById[state.Id] = state;
        }
    }

    /// <summary>Queues the actions of the groups that have this point as a trigger and whose condition holds.</summary>
    private void TriggerActionGroups(
        UploadContext batch,
        MachineTag tag,
        EdgeSample sample,
        string? previousValue)
    {
        if (batch.PointIndex is null || !batch.ActionGroupsByTriggerTag.TryGetValue(tag.Id, out var groups))
        {
            return;
        }
        // Only a real change triggers, and not a value replayed from the gateway buffer after a long outage.
        if (string.Equals(previousValue, sample.Value, StringComparison.Ordinal))
        {
            return;
        }
        var age = batch.Now - sample.TimestampUtc;
        if (age > TimeSpan.FromSeconds(options.Value.Integrator.MaximumTriggerAgeSeconds))
        {
            return;
        }
        var previousValues = new Dictionary<Guid, string?> { [tag.Id] = previousValue };
        foreach (var group in groups)
        {
            var state = batch.ActionGroupStateById.GetValueOrDefault(group.Id);
            if (state is null)
            {
                state = new ActionGroupState(group.Id);
                Db.ActionGroupStates.Add(state);
                batch.ActionGroupStateById[group.Id] = state;
            }
            actionTriggers.Trigger(
                group,
                ActionTrigger.PointChange,
                tag.Id,
                batch.PointIndex,
                batch.SnapshotById,
                previousValues,
                state,
                batch.Now);
        }
    }

    private async Task ApplyConnectionReportsAsync(
        UploadContext batch,
        IReadOnlyList<EdgeConnectionReport> reports,
        CancellationToken cancellationToken)
    {
        foreach (var report in reports)
        {
            if (!batch.ConnectionById.TryGetValue(report.ConnectionId, out var connection))
            {
                continue;
            }
            var connectionStatus = GetConnectionStatus(batch, connection);
            var changed = connectionStatus.Report(report.State, report.AtUtc, report.Error, report.ReconnectCount);
            if (changed)
            {
                var message = $"Connection {connection.Code} {report.State}";
                if (!string.IsNullOrWhiteSpace(report.Error))
                {
                    message = message + ": " + report.Error;
                }
                Db.MachineEvents.Add(new MachineEvent(
                    connection.MachineId,
                    connection.Id,
                    MachineEventKind.Connection,
                    message,
                    report.AtUtc));
            }
            var machineIsConnected = MachineHasConnectedConnection(batch, connection.MachineId);
            var machineStatus = GetMachineStatus(batch, connection.MachineId);
            machineStatus.SetConnected(machineIsConnected);
            RecomputeMachineState(batch, connection.MachineId, report.AtUtc);
        }
        await Task.CompletedTask;
    }

    private async Task ApplySamplesAsync(
        UploadContext batch,
        IReadOnlyList<EdgeSample> samples,
        CancellationToken cancellationToken)
    {
        var orderedSamples = samples.OrderBy(sample => sample.TimestampUtc);
        foreach (var sample in orderedSamples)
        {
            if (!batch.TagById.TryGetValue(sample.TagId, out var tagEntry))
            {
                // Unknown tag: the gateway still runs an older configuration. It reloads at the next check.
                continue;
            }
            var (tag, connection) = tagEntry;
            var machineId = connection.MachineId;
            var connectionStatus = GetConnectionStatus(batch, connection);
            connectionStatus.DataReceived(sample.TimestampUtc);

            var snapshot = batch.SnapshotById.GetValueOrDefault(tag.Id);
            if (snapshot is null)
            {
                snapshot = new TagSnapshot(tag.Id, connection.Id, machineId);
                Db.TagSnapshots.Add(snapshot);
                batch.SnapshotById[tag.Id] = snapshot;
            }
            var previousValue = snapshot.Value;
            var previousNumber = snapshot.NumericValue;
            var previousQuality = snapshot.Quality;
            var isNewer = snapshot.Update(sample.Value, sample.Quality, sample.TimestampUtc, batch.Now);
            if (tag.IsHistorized)
            {
                Db.TagSamples.Add(new TagSample(tag.Id, machineId, sample.Value, sample.Quality, sample.TimestampUtc));
            }
            if (!isNewer || sample.Quality == TagQuality.Bad)
            {
                continue;
            }
            batch.ChangedMachines.Add(machineId);

            ApplyRole(batch, tag, connection, sample, previousNumber, previousQuality);
            await ApplyAlarmRulesAsync(batch, tag, connection, sample, cancellationToken);
            await ApplyHandshakesAsync(batch, tag, connection, sample, previousValue, cancellationToken);
            TriggerActionGroups(batch, tag, sample, previousValue);
        }
    }

    private void ApplyRole(
        UploadContext batch,
        MachineTag tag,
        MachineConnection connection,
        EdgeSample sample,
        decimal? previousNumber,
        TagQuality previousQuality)
    {
        var machineId = connection.MachineId;
        switch (tag.Role)
        {
            case SignalRole.Running:
            case SignalRole.Fault:
            case SignalRole.Setup:
                var machineStatus = GetMachineStatus(batch, machineId);
                machineStatus.SetSignal(tag.Role, SignalProcessing.IsTrue(sample.Value));
                RecomputeMachineState(batch, machineId, sample.TimestampUtc);
                break;
            case SignalRole.GoodCount:
            case SignalRole.ScrapCount:
                var currentNumber = SignalProcessing.ParseNumber(sample.Value);
                if (currentNumber is null)
                {
                    break;
                }
                // After a bad reading the previous value is not trusted as a baseline.
                decimal? baseline = previousNumber;
                if (previousQuality == TagQuality.Bad)
                {
                    baseline = null;
                }
                var increment = SignalProcessing.CounterIncrement(baseline, currentNumber.Value);
                if (increment <= 0 || !connection.AutoReportProduction)
                {
                    break;
                }
                var counts = batch.CountsByMachine.GetValueOrDefault(machineId);
                if (tag.Role == SignalRole.GoodCount)
                {
                    counts.Good = counts.Good + increment;
                }
                else
                {
                    counts.Scrap = counts.Scrap + increment;
                }
                batch.CountsByMachine[machineId] = counts;
                break;
            case SignalRole.CycleTimeSeconds:
                var cycleSeconds = SignalProcessing.ParseNumber(sample.Value);
                if (cycleSeconds is not null)
                {
                    GetMachineStatus(batch, machineId).RecordCycle(cycleSeconds.Value, sample.TimestampUtc);
                }
                break;
        }
    }

    private async Task ApplyAlarmRulesAsync(
        UploadContext batch,
        MachineTag tag,
        MachineConnection connection,
        EdgeSample sample,
        CancellationToken cancellationToken)
    {
        foreach (var alarmRule in connection.AlarmRules)
        {
            if (!alarmRule.IsEnabled || alarmRule.TagId != tag.Id)
            {
                continue;
            }
            var conditionMet = alarmRule.IsMetBy(sample.Value);
            var activeAlarm = batch.ActiveAlarmByRule.GetValueOrDefault(alarmRule.Id);
            if (conditionMet && activeAlarm is null)
            {
                var alarm = new MachineAlarm(alarmRule, connection.MachineId, sample.Value, sample.TimestampUtc);
                Db.MachineAlarms.Add(alarm);
                batch.ActiveAlarmByRule[alarmRule.Id] = alarm;
                batch.ChangedAlarms.Add((connection.MachineId, alarm.Id));
                Db.MachineEvents.Add(new MachineEvent(
                    connection.MachineId,
                    connection.Id,
                    MachineEventKind.Alarm,
                    $"Alarm {alarmRule.Code} ({alarmRule.Severity}) raised: {alarmRule.Message} (value {sample.Value})",
                    sample.TimestampUtc));
                if (alarmRule.RaiseAndon)
                {
                    await RaiseAndonForAlarmAsync(batch, alarm, alarmRule, connection, cancellationToken);
                }
            }
            else if (!conditionMet && activeAlarm is not null)
            {
                activeAlarm.Clear(sample.TimestampUtc);
                batch.ActiveAlarmByRule.Remove(alarmRule.Id);
                batch.ChangedAlarms.Add((connection.MachineId, activeAlarm.Id));
                Db.MachineEvents.Add(new MachineEvent(
                    connection.MachineId,
                    connection.Id,
                    MachineEventKind.Alarm,
                    $"Alarm {alarmRule.Code} cleared (value {sample.Value})",
                    sample.TimestampUtc));
            }
        }
    }

    private async Task RaiseAndonForAlarmAsync(
        UploadContext batch,
        MachineAlarm alarm,
        AlarmRule alarmRule,
        MachineConnection connection,
        CancellationToken cancellationToken)
    {
        var place = batch.PlaceByMachine.GetValueOrDefault(connection.MachineId);
        if (place is null)
        {
            return;
        }
        var number = await data.NextAndonNumberAsync(cancellationToken);
        // Numbers of calls raised earlier in the same upload are not yet in the database.
        number = NextUnusedNumber(number, batch.RaisedAndonCalls.Count);
        var call = new AndonCall(
            number,
            new AndonLocation(place.PlantId, place.ProductionLineId, place.WorkCenterId, place.MachineId),
            alarmRule.AndonCategory,
            AndonSource.MachineAlarm,
            $"Machine {place.Code}: {alarmRule.Message}",
            "machine:" + place.Code,
            batch.Now,
            alarm.Id);
        Db.AndonCalls.Add(call);
        alarm.LinkAndonCall(call.Id);
        batch.RaisedAndonCalls.Add(call.Id);
        batch.AndonRules ??= await andonEscalator.ActiveRulesAsync(cancellationToken);
        await andonEscalator.EscalateAsync(call, batch.AndonRules, "machine " + place.Code, batch.Now, cancellationToken);
    }

    private static string NextUnusedNumber(string number, int alreadyRaisedInBatch)
    {
        if (alreadyRaisedInBatch == 0)
        {
            return number;
        }
        var sequence = int.Parse(number.AsSpan(3));
        return "AN-" + (sequence + alreadyRaisedInBatch).ToString("D6");
    }

    private async Task ApplyHandshakesAsync(
        UploadContext batch,
        MachineTag tag,
        MachineConnection connection,
        EdgeSample sample,
        string? previousValue,
        CancellationToken cancellationToken)
    {
        foreach (var handshake in connection.Handshakes)
        {
            if (!handshake.IsEnabled || handshake.TriggerTagId != tag.Id)
            {
                continue;
            }
            // A handshake fires on the change to the trigger value, not while the value stays there.
            var isTriggered = handshake.IsTriggeredBy(sample.Value);
            var wasTriggered = previousValue is not null && handshake.IsTriggeredBy(previousValue);
            if (!isTriggered || wasTriggered)
            {
                continue;
            }
            var place = batch.PlaceByMachine.GetValueOrDefault(connection.MachineId);
            var machineCode = place?.Code ?? "?";
            var result = await ExecuteHandshakeAsync(handshake, connection.MachineId, machineCode, batch.Now, cancellationToken);

            string answer;
            if (result.Succeeded)
            {
                answer = handshake.SuccessValue;
            }
            else
            {
                answer = handshake.FailureValue;
            }
            Db.TagWriteCommands.Add(new TagWriteCommand(
                batch.GatewayId,
                connection.Id,
                connection.MachineId,
                handshake.AcknowledgeTagId,
                answer,
                $"Handshake {handshake.Code} answer",
                "handshake:" + handshake.Code,
                batch.Now,
                TimeSpan.FromSeconds(options.Value.WriteCommandLifetimeSeconds)));
            string outcome;
            if (result.Succeeded)
            {
                outcome = "OK";
            }
            else
            {
                outcome = "NOK";
            }
            Db.MachineEvents.Add(new MachineEvent(
                connection.MachineId,
                connection.Id,
                MachineEventKind.Handshake,
                $"Handshake {handshake.Code} ({handshake.Action}) {outcome}: {result.Message}",
                sample.TimestampUtc));
        }
    }

    private async Task<MachineReportResult> ExecuteHandshakeAsync(
        HandshakeRule handshake,
        Guid machineId,
        string machineCode,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        switch (handshake.Action)
        {
            case HandshakeAction.ValidateRunningOperation:
                var running = await productionReporter.RunningOperationAsync(machineId, cancellationToken);
                if (running is null)
                {
                    return new MachineReportResult(false, "No operation is running on the machine.");
                }
                var (order, operation) = running.Value;
                if (order.Status == Domain.Production.OrderStatus.OnHold)
                {
                    return new MachineReportResult(false, $"Order {order.Number} is on hold.");
                }
                return new MachineReportResult(
                    true,
                    $"Order {order.Number} operation {operation.OperationNumber} is running.");
            case HandshakeAction.ConfirmGoodPart:
                return await productionReporter.ReportAsync(
                    machineId,
                    machineCode,
                    1,
                    0,
                    "Handshake " + handshake.Code,
                    now,
                    cancellationToken);
            case HandshakeAction.ConfirmScrapPart:
                return await productionReporter.ReportAsync(
                    machineId,
                    machineCode,
                    0,
                    1,
                    "Handshake " + handshake.Code,
                    now,
                    cancellationToken);
            default:
                return new MachineReportResult(false, $"Unknown handshake action {handshake.Action}.");
        }
    }

    private async Task ReportProductionAsync(UploadContext batch, CancellationToken cancellationToken)
    {
        foreach (var (machineId, counts) in batch.CountsByMachine)
        {
            var place = batch.PlaceByMachine.GetValueOrDefault(machineId);
            var machineCode = place?.Code ?? "?";
            var result = await productionReporter.ReportAsync(
                machineId,
                machineCode,
                counts.Good,
                counts.Scrap,
                "Machine counter",
                batch.Now,
                cancellationToken);
            if (!result.Succeeded)
            {
                logger.LogInformation("Machine {Machine}: {Message}", machineCode, result.Message);
            }
            Db.MachineEvents.Add(new MachineEvent(
                machineId,
                null,
                MachineEventKind.Production,
                result.Message,
                batch.Now));
        }
    }

    // ---- state helpers -------------------------------------------------------------------------

    private ConnectionStatus GetConnectionStatus(UploadContext batch, MachineConnection connection)
    {
        var connectionStatus = batch.ConnectionStatusById.GetValueOrDefault(connection.Id);
        if (connectionStatus is null)
        {
            connectionStatus = new ConnectionStatus(connection.Id, connection.MachineId);
            Db.ConnectionStatuses.Add(connectionStatus);
            batch.ConnectionStatusById[connection.Id] = connectionStatus;
        }
        return connectionStatus;
    }

    private MachineStatus GetMachineStatus(UploadContext batch, Guid machineId)
    {
        var machineStatus = batch.MachineStatusById.GetValueOrDefault(machineId);
        if (machineStatus is null)
        {
            machineStatus = new MachineStatus(machineId);
            Db.MachineStatuses.Add(machineStatus);
            batch.MachineStatusById[machineId] = machineStatus;
        }
        return machineStatus;
    }

    private static bool MachineHasConnectedConnection(UploadContext batch, Guid machineId)
    {
        foreach (var connection in batch.ConnectionById.Values)
        {
            if (connection.MachineId != machineId || !connection.IsEnabled)
            {
                continue;
            }
            var connectionStatus = batch.ConnectionStatusById.GetValueOrDefault(connection.Id);
            if (connectionStatus?.State == ConnectionState.Connected)
            {
                return true;
            }
        }
        return false;
    }

    private void RecomputeMachineState(UploadContext batch, Guid machineId, DateTimeOffset atUtc)
    {
        var machineStatus = GetMachineStatus(batch, machineId);
        var previousState = machineStatus.Recompute(atUtc);
        if (previousState is null)
        {
            return;
        }
        batch.ChangedMachines.Add(machineId);
        if (batch.OpenStateRecordByMachine.TryGetValue(machineId, out var openRecord))
        {
            openRecord.Close(atUtc);
        }
        var newRecord = new MachineStateRecord(machineId, machineStatus.State, atUtc);
        Db.MachineStateRecords.Add(newRecord);
        batch.OpenStateRecordByMachine[machineId] = newRecord;
        Db.MachineEvents.Add(new MachineEvent(
            machineId,
            null,
            MachineEventKind.State,
            $"State {previousState} → {machineStatus.State}",
            atUtc));
    }

    private async Task PublishLiveUpdatesAsync(
        HashSet<Guid> changedMachines,
        List<(Guid MachineId, Guid AlarmId)> changedAlarms,
        List<Guid> raisedAndonCalls,
        CancellationToken cancellationToken)
    {
        try
        {
            foreach (var machineId in changedMachines)
            {
                await liveUpdates.MachineChangedAsync(machineId, cancellationToken);
            }
            foreach (var (machineId, alarmId) in changedAlarms)
            {
                await liveUpdates.AlarmChangedAsync(machineId, alarmId, cancellationToken);
            }
            foreach (var andonCallId in raisedAndonCalls)
            {
                await liveUpdates.AndonChangedAsync(andonCallId, cancellationToken);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Live push is a convenience; the data is saved and screens refresh on their own.
            logger.LogWarning(exception, "Publishing live updates failed");
        }
    }
}
