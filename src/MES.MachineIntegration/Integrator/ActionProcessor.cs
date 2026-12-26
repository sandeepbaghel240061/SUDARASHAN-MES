using MES.Application.Abstractions;
using MES.Domain.Machines;
using MES.MachineIntegration.Services;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MES.MachineIntegration.Integrator;

public sealed record ActionProcessorResult(
    int GroupsTriggered,
    int RunsSucceeded,
    int RunsFailed,
    int RunsRetryScheduled,
    int RunsExpired,
    int RowsArchived,
    int RowsDeleted)
{
    public bool DidAnything =>
        GroupsTriggered > 0 || RunsSucceeded > 0 || RunsFailed > 0 || RunsRetryScheduled > 0 || RunsExpired > 0
        || RowsArchived > 0 || RowsDeleted > 0;
}

public interface IActionProcessor
{
    /// <summary>
    /// One round of work for the current tenant (the caller sets the tenant): triggers that are due, expiry, the
    /// queued runs, and (when asked) moving old finished runs to the historical database.
    /// </summary>
    /// <param name="isFirstRound">True for the first round after the host started: start-up groups run and runs that
    /// were interrupted by the stop are put back in the queue.</param>
    Task<ActionProcessorResult> RunAsync(bool isFirstRound, bool includeHousekeeping, CancellationToken cancellationToken = default);

    /// <summary>Runs the shut-down groups of the current tenant and carries out their actions at once.</summary>
    Task<ActionProcessorResult> RunShutdownAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// The engine behind action groups. It turns time-based triggers into queued runs, carries out queued runs (one at a
/// time per synchronization queue, in the order they were raised), retries failures, drops stale runs and moves
/// finished runs to the historical database. Point-change triggers are queued by the edge sync when values arrive.
/// </summary>
internal sealed class ActionProcessor(
    MachineData data,
    ActionTriggerService triggerService,
    ActionRunner runner,
    IActionExecutionArchive archive,
    IClock clock,
    IOptions<MachineIntegrationOptions> options,
    ILogger<ActionProcessor> logger) : IActionProcessor
{
    private IApplicationDbContext Db => data.Db;
    private IntegratorOptions Settings => options.Value.Integrator;

    public async Task<ActionProcessorResult> RunAsync(
        bool isFirstRound,
        bool includeHousekeeping,
        CancellationToken cancellationToken = default)
    {
        var groupsTriggered = 0;
        if (isFirstRound)
        {
            await RequeueInterruptedRunsAsync(cancellationToken);
            groupsTriggered = groupsTriggered + await TriggerGroupsAsync(
                ActionTrigger.Startup,
                actionGroup => actionGroup.ExecuteOnStartup,
                cancellationToken);
        }
        groupsTriggered = groupsTriggered + await TriggerIntervalGroupsAsync(cancellationToken);
        var runsExpired = await ExpireStaleRunsAsync(cancellationToken);
        var outcome = await ExecuteDueRunsAsync(cancellationToken);
        var rowsArchived = 0;
        var rowsDeleted = 0;
        if (includeHousekeeping)
        {
            (rowsArchived, rowsDeleted) = await MoveOrDeleteOldRunsAsync(cancellationToken);
        }
        return new ActionProcessorResult(
            groupsTriggered,
            outcome.Succeeded,
            outcome.Failed,
            outcome.RetryScheduled,
            runsExpired,
            rowsArchived,
            rowsDeleted);
    }

    public async Task<ActionProcessorResult> RunShutdownAsync(CancellationToken cancellationToken = default)
    {
        var groupsTriggered = await TriggerGroupsAsync(
            ActionTrigger.Shutdown,
            actionGroup => actionGroup.ExecuteOnShutdown,
            cancellationToken);
        var outcome = await ExecuteDueRunsAsync(cancellationToken);
        return new ActionProcessorResult(groupsTriggered, outcome.Succeeded, outcome.Failed, outcome.RetryScheduled, 0, 0, 0);
    }

    // ---- triggers -------------------------------------------------------------------------------

    private async Task RequeueInterruptedRunsAsync(CancellationToken cancellationToken)
    {
        // A run that was Running when the host stopped did not finish; it is tried again (at least once semantics).
        var interruptedRuns = await Db.ActionExecutions
            .Where(execution => execution.Status == ActionExecutionStatus.Running)
            .ToListAsync(cancellationToken);
        foreach (var run in interruptedRuns)
        {
            run.Fail(clock.UtcNow, "Interrupted by a restart of the host.", 0);
        }
        if (interruptedRuns.Count > 0)
        {
            await Db.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task<List<ActionGroup>> LoadRunnableGroupsAsync(CancellationToken cancellationToken)
    {
        var enabledGatewayIds = await Db.EdgeGateways
            .AsNoTracking()
            .Where(edgeGateway => edgeGateway.IsEnabled && edgeGateway.IntegratorMode == IntegratorExecutionMode.Server)
            .Select(edgeGateway => edgeGateway.Id)
            .ToListAsync(cancellationToken);
        return await Db.ActionGroups
            .AsNoTracking()
            .Include(actionGroup => actionGroup.Points)
            .Include(actionGroup => actionGroup.Actions)
            .AsSplitQuery()
            .Where(actionGroup => actionGroup.IsEnabled && enabledGatewayIds.Contains(actionGroup.EdgeGatewayId))
            .ToListAsync(cancellationToken);
    }

    private async Task<int> TriggerGroupsAsync(
        ActionTrigger trigger,
        Func<ActionGroup, bool> selectGroup,
        CancellationToken cancellationToken)
    {
        var groups = (await LoadRunnableGroupsAsync(cancellationToken)).Where(selectGroup).ToList();
        if (groups.Count == 0)
        {
            return 0;
        }
        var queued = await QueueGroupsAsync(groups, trigger, cancellationToken);
        await Db.SaveChangesAsync(cancellationToken);
        return queued;
    }

    private async Task<int> TriggerIntervalGroupsAsync(CancellationToken cancellationToken)
    {
        var groups = (await LoadRunnableGroupsAsync(cancellationToken))
            .Where(actionGroup => actionGroup.IntervalSeconds is not null)
            .ToList();
        if (groups.Count == 0)
        {
            return 0;
        }
        var now = clock.UtcNow;
        var groupIds = groups.Select(actionGroup => actionGroup.Id).ToList();
        var states = await Db.ActionGroupStates
            .Where(actionGroupState => groupIds.Contains(actionGroupState.Id))
            .ToDictionaryAsync(actionGroupState => actionGroupState.Id, cancellationToken);

        var dueGroups = new List<ActionGroup>();
        foreach (var group in groups)
        {
            var state = states.GetValueOrDefault(group.Id);
            if (state is null)
            {
                state = new ActionGroupState(group.Id);
                Db.ActionGroupStates.Add(state);
                states[group.Id] = state;
            }
            if (state.LastIntervalCheckUtc is null)
            {
                // A new group waits one full interval before its first run.
                state.IntervalChecked(now);
                continue;
            }
            var nextCheck = state.LastIntervalCheckUtc.Value.AddSeconds(group.IntervalSeconds!.Value);
            if (now >= nextCheck)
            {
                state.IntervalChecked(now);
                dueGroups.Add(group);
            }
        }
        var queued = 0;
        if (dueGroups.Count > 0)
        {
            queued = await QueueGroupsAsync(dueGroups, ActionTrigger.Interval, cancellationToken, states);
        }
        await Db.SaveChangesAsync(cancellationToken);
        return queued;
    }

    /// <summary>Queues the runs of the groups with the current point values. Returns the number of groups queued.</summary>
    private async Task<int> QueueGroupsAsync(
        IReadOnlyList<ActionGroup> groups,
        ActionTrigger trigger,
        CancellationToken cancellationToken,
        Dictionary<Guid, ActionGroupState>? knownStates = null)
    {
        var gatewayIds = groups.Select(actionGroup => actionGroup.EdgeGatewayId).Distinct().ToList();
        var connections = await data
            .ConnectionsWithDetails(tracking: false)
            .Where(machineConnection => gatewayIds.Contains(machineConnection.EdgeGatewayId))
            .ToListAsync(cancellationToken);
        var indexByGateway = new Dictionary<Guid, PointIndex>();
        foreach (var gatewayId in gatewayIds)
        {
            indexByGateway[gatewayId] = new PointIndex(
                connections.Where(machineConnection => machineConnection.EdgeGatewayId == gatewayId));
        }
        var tagIds = groups.SelectMany(actionGroup => actionGroup.Points).Select(point => point.TagId).Distinct().ToList();
        var snapshots = await Db.TagSnapshots
            .AsNoTracking()
            .Where(tagSnapshot => tagIds.Contains(tagSnapshot.Id))
            .ToDictionaryAsync(tagSnapshot => tagSnapshot.Id, cancellationToken);

        var states = knownStates ?? [];
        var missingStateIds = groups.Select(actionGroup => actionGroup.Id).Where(groupId => !states.ContainsKey(groupId)).ToList();
        if (missingStateIds.Count > 0)
        {
            var loadedStates = await Db.ActionGroupStates
                .Where(actionGroupState => missingStateIds.Contains(actionGroupState.Id))
                .ToListAsync(cancellationToken);
            foreach (var loadedState in loadedStates)
            {
                states[loadedState.Id] = loadedState;
            }
        }

        var queued = 0;
        var now = clock.UtcNow;
        foreach (var group in groups)
        {
            var state = states.GetValueOrDefault(group.Id);
            if (state is null)
            {
                state = new ActionGroupState(group.Id);
                Db.ActionGroupStates.Add(state);
                states[group.Id] = state;
            }
            var outcome = triggerService.Trigger(
                group,
                trigger,
                null,
                indexByGateway[group.EdgeGatewayId],
                snapshots,
                new Dictionary<Guid, string?>(),
                state,
                now);
            if (outcome == TriggerOutcome.Queued)
            {
                queued = queued + 1;
            }
        }
        return queued;
    }

    // ---- the queue ------------------------------------------------------------------------------

    private async Task<int> ExpireStaleRunsAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var expiresBefore = now.AddSeconds(-Settings.NonPersistentExpirySeconds);
        var staleRuns = await Db.ActionExecutions
            .Where(execution => execution.Status == ActionExecutionStatus.Pending
                && !execution.IsPersistent
                && execution.CreatedAtUtc < expiresBefore)
            .Take(1000)
            .ToListAsync(cancellationToken);
        foreach (var run in staleRuns)
        {
            run.Abandon(now, $"Not carried out within {Settings.NonPersistentExpirySeconds} s and the action is not persistent.");
        }
        if (staleRuns.Count > 0)
        {
            await Db.SaveChangesAsync(cancellationToken);
        }
        return staleRuns.Count;
    }

    private sealed record RoundOutcome(int Succeeded, int Failed, int RetryScheduled);

    private async Task<RoundOutcome> ExecuteDueRunsAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var maximumRuns = Math.Max(1, Settings.MaximumRunsPerRound);
        var dueRuns = await Db.ActionExecutions
            .Where(execution => execution.Status == ActionExecutionStatus.Pending && execution.NextAttemptAtUtc <= now)
            .OrderBy(execution => execution.CreatedAtUtc)
            .ThenBy(execution => execution.Sequence)
            .Take(maximumRuns * 4)
            .ToListAsync(cancellationToken);
        if (dueRuns.Count == 0)
        {
            return new RoundOutcome(0, 0, 0);
        }

        var queueHeads = await FindQueueHeadsAsync(dueRuns, cancellationToken);
        var groupIds = dueRuns.Select(run => run.ActionGroupId).Distinct().ToList();
        var groups = await Db.ActionGroups
            .AsNoTracking()
            .Include(actionGroup => actionGroup.Actions)
            .Where(actionGroup => groupIds.Contains(actionGroup.Id))
            .ToDictionaryAsync(actionGroup => actionGroup.Id, cancellationToken);
        var gatewayIds = dueRuns.Select(run => run.EdgeGatewayId).Distinct().ToList();
        var gateways = await Db.EdgeGateways
            .AsNoTracking()
            .Where(edgeGateway => gatewayIds.Contains(edgeGateway.Id))
            .ToDictionaryAsync(edgeGateway => edgeGateway.Id, cancellationToken);

        var succeeded = 0;
        var failed = 0;
        var retryScheduled = 0;
        var started = 0;
        foreach (var run in dueRuns)
        {
            if (started >= maximumRuns)
            {
                break;
            }
            // Runs of a synchronization queue go one at a time, oldest first.
            if (run.QueueName is not null && queueHeads.GetValueOrDefault(run.QueueName) != run.Id)
            {
                continue;
            }
            started = started + 1;

            var action = groups.GetValueOrDefault(run.ActionGroupId)?.Actions.FirstOrDefault(
                actionDefinition => actionDefinition.Id == run.ActionId);
            if (action is null || !gateways.TryGetValue(run.EdgeGatewayId, out var gateway))
            {
                run.Abandon(clock.UtcNow, "The action or its action group was removed.");
                await Db.SaveChangesAsync(cancellationToken);
                continue;
            }

            run.Start(clock.UtcNow);
            await Db.SaveChangesAsync(cancellationToken);
            try
            {
                var result = await runner.RunAsync(run, action, gateway, cancellationToken);
                run.Succeed(clock.UtcNow, result);
                succeeded = succeeded + 1;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // The host is stopping; the run stays Running and is put back in the queue at the next start.
                throw;
            }
            catch (Exception exception)
            {
                // The action added nothing to the unit of work before failing; see ActionRunner.
                run.Fail(clock.UtcNow, exception.Message, action.RetryDelaySeconds);
                if (run.Status == ActionExecutionStatus.Failed)
                {
                    failed = failed + 1;
                    logger.LogWarning(
                        "Action {Action} of group {Group} failed after {Attempts} attempt(s): {Error}",
                        run.ActionCode,
                        run.GroupCode,
                        run.Attempts,
                        exception.Message);
                }
                else
                {
                    retryScheduled = retryScheduled + 1;
                }
            }
            await Db.SaveChangesAsync(cancellationToken);
        }
        return new RoundOutcome(succeeded, failed, retryScheduled);
    }

    /// <summary>For every queue with a due run: the id of the oldest unfinished run of that queue.</summary>
    private async Task<Dictionary<string, Guid>> FindQueueHeadsAsync(
        IReadOnlyList<ActionExecution> dueRuns,
        CancellationToken cancellationToken)
    {
        var queueNames = dueRuns
            .Where(run => run.QueueName is not null)
            .Select(run => run.QueueName!)
            .Distinct()
            .ToList();
        var heads = new Dictionary<string, Guid>();
        if (queueNames.Count == 0)
        {
            return heads;
        }
        var unfinishedRuns = await Db.ActionExecutions
            .AsNoTracking()
            .Where(execution => execution.QueueName != null
                && queueNames.Contains(execution.QueueName)
                && (execution.Status == ActionExecutionStatus.Pending || execution.Status == ActionExecutionStatus.Running))
            .OrderBy(execution => execution.CreatedAtUtc)
            .ThenBy(execution => execution.Sequence)
            .Select(execution => new { execution.Id, execution.QueueName })
            .ToListAsync(cancellationToken);
        foreach (var unfinishedRun in unfinishedRuns)
        {
            heads.TryAdd(unfinishedRun.QueueName!, unfinishedRun.Id);
        }
        return heads;
    }

    // ---- history --------------------------------------------------------------------------------

    private async Task<(int Archived, int Deleted)> MoveOrDeleteOldRunsAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        if (!archive.IsConfigured)
        {
            var retentionCutoff = now.AddDays(-Settings.ExecutionRetentionDays);
            var deleted = await Db.ActionExecutions
                .Where(execution => execution.CompletedAtUtc != null && execution.CompletedAtUtc < retentionCutoff)
                .ExecuteDeleteAsync(cancellationToken);
            return (0, deleted);
        }

        var liveCutoff = now.AddDays(-Settings.LiveExecutionDays);
        var finishedRuns = await Db.ActionExecutions
            .AsNoTracking()
            .Where(execution => execution.CompletedAtUtc != null && execution.CompletedAtUtc < liveCutoff)
            .OrderBy(execution => execution.CompletedAtUtc)
            .Take(Math.Max(100, options.Value.ArchiveBatchSize))
            .ToListAsync(cancellationToken);
        if (finishedRuns.Count == 0)
        {
            return (0, 0);
        }
        var archivedRuns = finishedRuns
            .Select(run => new ArchivedActionExecution(
                run.Id,
                run.TenantId,
                run.EdgeGatewayId,
                run.ActionGroupId,
                run.GroupCode,
                run.ActionCode,
                run.Trigger.ToString(),
                run.Status.ToString(),
                run.Attempts,
                run.SnapshotJson,
                run.CreatedAtUtc,
                run.CompletedAtUtc,
                run.Error,
                run.Result))
            .ToList();
        // Written to the historical database first and removed from the production database afterwards; a failed
        // removal is repeated in the next round and the archive skips rows it already has.
        await archive.ArchiveAsync(archivedRuns, cancellationToken);
        var runIds = finishedRuns.Select(run => run.Id).ToList();
        await Db.ActionExecutions.Where(execution => runIds.Contains(execution.Id)).ExecuteDeleteAsync(cancellationToken);
        return (finishedRuns.Count, 0);
    }
}
