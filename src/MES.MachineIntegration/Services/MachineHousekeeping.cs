using MES.Application.Abstractions;
using MES.Domain.Machines;
using MES.Notification;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MES.MachineIntegration.Services;

public sealed record HousekeepingResult(
    int AndonEscalations,
    int ConnectionsMarkedOffline,
    int WriteCommandsExpired,
    int RowsArchived,
    int RowsDeleted,
    int EmailsSent);

public interface IMachineHousekeeping
{
    /// <summary>One round of background work for the current tenant (the caller sets the tenant).</summary>
    Task<HousekeepingResult> RunAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Periodic background work: Andon escalation, offline detection of silent gateways, expiry of write commands,
/// moving old machine history from the production database (PDS) to the historical database (ODS), and the e-mail
/// outbox.
/// </summary>
internal sealed class MachineHousekeeping(
    MachineData data,
    AndonEscalator escalator,
    IMachineHistoryArchive archive,
    IEmailDispatcher emailDispatcher,
    IClock clock,
    IOptions<MachineIntegrationOptions> options,
    ILiveUpdatePublisher liveUpdates,
    ILogger<MachineHousekeeping> logger) : IMachineHousekeeping
{
    private IApplicationDbContext Db => data.Db;

    public async Task<HousekeepingResult> RunAsync(CancellationToken cancellationToken = default)
    {
        var andonEscalations = await EscalateAndonCallsAsync(cancellationToken);
        var connectionsMarkedOffline = await MarkSilentGatewaysOfflineAsync(cancellationToken);
        var writeCommandsExpired = await ExpireWriteCommandsAsync(cancellationToken);
        var (rowsArchived, rowsDeleted) = await MoveOrDeleteOldHistoryAsync(cancellationToken);
        var emailsSent = await emailDispatcher.DispatchAsync(cancellationToken);
        return new HousekeepingResult(
            andonEscalations,
            connectionsMarkedOffline,
            writeCommandsExpired,
            rowsArchived,
            rowsDeleted,
            emailsSent);
    }

    private async Task<int> EscalateAndonCallsAsync(CancellationToken cancellationToken)
    {
        var openCalls = await Db.AndonCalls
            .Where(andonCall => andonCall.Status == AndonStatus.Open)
            .ToListAsync(cancellationToken);
        if (openCalls.Count == 0)
        {
            return 0;
        }
        var rules = await escalator.ActiveRulesAsync(cancellationToken);
        var now = clock.UtcNow;
        var escalations = 0;
        var escalatedCalls = new List<Guid>();
        foreach (var call in openCalls)
        {
            if (AndonEscalationPolicy.DueRules(call, rules, now).Count == 0)
            {
                continue;
            }
            var locationText = await escalator.LocationTextAsync(call, cancellationToken);
            var levelsReached = await escalator.EscalateAsync(call, rules, locationText, now, cancellationToken);
            escalations = escalations + levelsReached;
            escalatedCalls.Add(call.Id);
        }
        await Db.SaveChangesAsync(cancellationToken);
        foreach (var callId in escalatedCalls)
        {
            await liveUpdates.AndonChangedAsync(callId, cancellationToken);
        }
        return escalations;
    }

    private async Task<int> MarkSilentGatewaysOfflineAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var silentSince = now.AddSeconds(-options.Value.GatewayOfflineAfterSeconds);
        var silentGatewayIds = await Db.EdgeGatewayStatuses
            .Where(edgeGatewayStatus => edgeGatewayStatus.LastSeenAtUtc != null && edgeGatewayStatus.LastSeenAtUtc < silentSince)
            .Select(edgeGatewayStatus => edgeGatewayStatus.Id)
            .ToListAsync(cancellationToken);
        if (silentGatewayIds.Count == 0)
        {
            return 0;
        }
        var connectionIds = await Db.MachineConnections
            .Where(machineConnection => silentGatewayIds.Contains(machineConnection.EdgeGatewayId))
            .Select(machineConnection => machineConnection.Id)
            .ToListAsync(cancellationToken);
        var connectedStatuses = await Db.ConnectionStatuses
            .Where(connectionStatus => connectionIds.Contains(connectionStatus.Id)
                && connectionStatus.State == ConnectionState.Connected)
            .ToListAsync(cancellationToken);
        if (connectedStatuses.Count == 0)
        {
            return 0;
        }

        var affectedMachineIds = new HashSet<Guid>();
        foreach (var connectionStatus in connectedStatuses)
        {
            connectionStatus.Report(
                ConnectionState.Disconnected,
                now,
                "The edge gateway stopped reporting.",
                connectionStatus.ReconnectCount);
            affectedMachineIds.Add(connectionStatus.MachineId);
            Db.MachineEvents.Add(new MachineEvent(
                connectionStatus.MachineId,
                connectionStatus.Id,
                MachineEventKind.Connection,
                "Connection marked disconnected: the edge gateway stopped reporting.",
                now));
        }

        var machineIdList = affectedMachineIds.ToList();
        var stillConnectedMachineIds = await Db.ConnectionStatuses
            .Where(connectionStatus => machineIdList.Contains(connectionStatus.MachineId)
                && connectionStatus.State == ConnectionState.Connected
                && !connectionIds.Contains(connectionStatus.Id))
            .Select(connectionStatus => connectionStatus.MachineId)
            .Distinct()
            .ToListAsync(cancellationToken);
        var machineStatuses = await Db.MachineStatuses
            .Where(machineStatus => machineIdList.Contains(machineStatus.Id))
            .ToListAsync(cancellationToken);
        var openRecords = await Db.MachineStateRecords
            .Where(machineStateRecord => machineIdList.Contains(machineStateRecord.MachineId) && machineStateRecord.EndUtc == null)
            .ToListAsync(cancellationToken);
        foreach (var machineStatus in machineStatuses)
        {
            machineStatus.SetConnected(stillConnectedMachineIds.Contains(machineStatus.Id));
            var previousState = machineStatus.Recompute(now);
            if (previousState is null)
            {
                continue;
            }
            foreach (var openRecord in openRecords)
            {
                if (openRecord.MachineId == machineStatus.Id)
                {
                    openRecord.Close(now);
                }
            }
            Db.MachineStateRecords.Add(new MachineStateRecord(machineStatus.Id, machineStatus.State, now));
            Db.MachineEvents.Add(new MachineEvent(
                machineStatus.Id,
                null,
                MachineEventKind.State,
                $"State {previousState} → {machineStatus.State}",
                now));
        }
        await Db.SaveChangesAsync(cancellationToken);
        foreach (var machineId in affectedMachineIds)
        {
            await liveUpdates.MachineChangedAsync(machineId, cancellationToken);
        }
        return connectedStatuses.Count;
    }

    private async Task<int> ExpireWriteCommandsAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var dueCommands = await Db.TagWriteCommands
            .Where(tagWriteCommand => (tagWriteCommand.Status == WriteCommandStatus.Pending
                    || tagWriteCommand.Status == WriteCommandStatus.Sent)
                && tagWriteCommand.ExpiresAtUtc <= now)
            .ToListAsync(cancellationToken);
        foreach (var command in dueCommands)
        {
            command.ExpireIfDue(now);
            Db.MachineEvents.Add(new MachineEvent(
                command.MachineId,
                command.ConnectionId,
                MachineEventKind.Write,
                $"Write of '{command.Value}' ({command.Reason}) expired before the gateway carried it out.",
                now));
        }
        await Db.SaveChangesAsync(cancellationToken);
        return dueCommands.Count;
    }

    private async Task<(int Archived, int Deleted)> MoveOrDeleteOldHistoryAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var now = clock.UtcNow;
        var deleted = 0;

        var receiptCutoff = now.AddDays(-2);
        deleted = deleted + await Db.EdgeBatchReceipts
            .Where(edgeBatchReceipt => edgeBatchReceipt.ReceivedAtUtc < receiptCutoff)
            .ExecuteDeleteAsync(cancellationToken);

        if (!archive.IsConfigured)
        {
            var tagCutoff = now.AddDays(-settings.TagHistoryRetentionDays);
            deleted = deleted + await Db.TagSamples
                .Where(tagSample => tagSample.TimestampUtc < tagCutoff)
                .ExecuteDeleteAsync(cancellationToken);
            var eventCutoff = now.AddDays(-settings.EventRetentionDays);
            deleted = deleted + await Db.MachineEvents
                .Where(machineEvent => machineEvent.OccurredAtUtc < eventCutoff)
                .ExecuteDeleteAsync(cancellationToken);
            return (0, deleted);
        }

        var liveCutoff = now.AddDays(-settings.LiveHistoryDays);
        var batchSize = Math.Max(100, settings.ArchiveBatchSize);
        var archived = 0;

        var tagSamples = await Db.TagSamples
            .AsNoTracking()
            .Where(tagSample => tagSample.TimestampUtc < liveCutoff)
            .OrderBy(tagSample => tagSample.TimestampUtc)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
        var statePeriods = await Db.MachineStateRecords
            .AsNoTracking()
            .Where(machineStateRecord => machineStateRecord.EndUtc != null && machineStateRecord.EndUtc < liveCutoff)
            .OrderBy(machineStateRecord => machineStateRecord.StartUtc)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
        var machineEvents = await Db.MachineEvents
            .AsNoTracking()
            .Where(machineEvent => machineEvent.OccurredAtUtc < liveCutoff)
            .OrderBy(machineEvent => machineEvent.OccurredAtUtc)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
        var machineAlarms = await Db.MachineAlarms
            .AsNoTracking()
            .Where(machineAlarm => machineAlarm.ClearedAtUtc != null && machineAlarm.ClearedAtUtc < liveCutoff)
            .OrderBy(machineAlarm => machineAlarm.RaisedAtUtc)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
        var nothingToMove = tagSamples.Count == 0 && statePeriods.Count == 0
            && machineEvents.Count == 0 && machineAlarms.Count == 0;
        if (nothingToMove)
        {
            return (0, deleted);
        }

        var archivedTagSamples = new List<ArchivedTagSample>();
        foreach (var sample in tagSamples)
        {
            archivedTagSamples.Add(new ArchivedTagSample(
                sample.Id,
                sample.TenantId,
                sample.TagId,
                sample.MachineId,
                sample.Value,
                sample.NumericValue,
                sample.Quality.ToString(),
                sample.TimestampUtc));
        }
        var archivedStatePeriods = new List<ArchivedStatePeriod>();
        foreach (var period in statePeriods)
        {
            archivedStatePeriods.Add(new ArchivedStatePeriod(
                period.Id,
                period.TenantId,
                period.MachineId,
                period.State.ToString(),
                period.StartUtc,
                period.EndUtc!.Value));
        }
        var archivedEvents = new List<ArchivedMachineEvent>();
        foreach (var machineEvent in machineEvents)
        {
            archivedEvents.Add(new ArchivedMachineEvent(
                machineEvent.Id,
                machineEvent.TenantId,
                machineEvent.MachineId,
                machineEvent.ConnectionId,
                machineEvent.Kind.ToString(),
                machineEvent.Message,
                machineEvent.OccurredAtUtc));
        }
        var archivedAlarms = new List<ArchivedMachineAlarm>();
        foreach (var alarm in machineAlarms)
        {
            archivedAlarms.Add(new ArchivedMachineAlarm(
                alarm.Id,
                alarm.TenantId,
                alarm.MachineId,
                alarm.AlarmRuleId,
                alarm.Code,
                alarm.Message,
                alarm.Severity.ToString(),
                alarm.TriggerValue,
                alarm.RaisedAtUtc,
                alarm.ClearedAtUtc!.Value,
                alarm.AcknowledgedAtUtc,
                alarm.AcknowledgedBy,
                alarm.AndonCallId));
        }

        // Written to the historical database first; removed from the production database only afterwards. If the
        // removal fails, the next round archives the same rows again, which the archive skips by id.
        await archive.ArchiveAsync(archivedTagSamples, archivedStatePeriods, archivedEvents, archivedAlarms, cancellationToken);

        var tagSampleIds = tagSamples.Select(sample => sample.Id).ToList();
        var statePeriodIds = statePeriods.Select(period => period.Id).ToList();
        var eventIds = machineEvents.Select(machineEvent => machineEvent.Id).ToList();
        var alarmIds = machineAlarms.Select(alarm => alarm.Id).ToList();
        await Db.InTransactionAsync(
            async () =>
            {
                await Db.TagSamples.Where(tagSample => tagSampleIds.Contains(tagSample.Id)).ExecuteDeleteAsync(cancellationToken);
                await Db.MachineStateRecords
                    .Where(machineStateRecord => statePeriodIds.Contains(machineStateRecord.Id))
                    .ExecuteDeleteAsync(cancellationToken);
                await Db.MachineEvents.Where(machineEvent => eventIds.Contains(machineEvent.Id)).ExecuteDeleteAsync(cancellationToken);
                await Db.MachineAlarms.Where(machineAlarm => alarmIds.Contains(machineAlarm.Id)).ExecuteDeleteAsync(cancellationToken);
            },
            cancellationToken);
        archived = tagSamples.Count + statePeriods.Count + machineEvents.Count + machineAlarms.Count;
        logger.LogInformation("Moved {Count} machine history rows to the historical database", archived);
        return (archived, deleted);
    }
}
