using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Machines;
using MES.Shared.Security;
using MES.MachineIntegration.Services;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.MachineIntegration.Integrator;

public interface IIntegratorMonitoringService
{
    Task<IntegratorSummaryDto> SummaryAsync(CancellationToken cancellationToken = default);

    /// <summary>The integrator tree: gateways, connections, point groups, points, action groups and actions, with status.</summary>
    Task<IReadOnlyList<IntegratorNodeDto>> TreeAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ActionExecutionDto>> ExecutionsAsync(ActionExecutionFilter filter, CancellationToken cancellationToken = default);

    /// <summary>
    /// The event log of the action groups: for every run when it was queued and how it ended (done, failed, cancelled).
    /// Searchable by text, filterable by group, status and time, and sortable by time.
    /// </summary>
    Task<IReadOnlyList<IntegratorEventDto>> EventLogAsync(IntegratorEventFilter filter, CancellationToken cancellationToken = default);

    /// <summary>Counts of runs per status, per queue and per action group, and the run added last.</summary>
    Task<ActionQueueStatisticsDto> QueueStatisticsAsync(Guid? gatewayId, CancellationToken cancellationToken = default);

    /// <summary>Puts every failed or abandoned run in the scope back in the queue.</summary>
    Task<ActionQueueBulkResultDto> RetryFailedAsync(ActionQueueScope scope, CancellationToken cancellationToken = default);

    /// <summary>Removes runs from the queue (finished runs, and optionally runs that still wait). Audited.</summary>
    Task<ActionQueueBulkResultDto> PurgeAsync(PurgeActionQueueRequest request, CancellationToken cancellationToken = default);

    /// <summary>Puts a failed or abandoned run back in the queue with a fresh set of attempts.</summary>
    Task<ActionExecutionDto> RetryAsync(Guid executionId, CancellationToken cancellationToken = default);

    /// <summary>Cancels a run that is waiting in the queue.</summary>
    Task<ActionExecutionDto> AbandonAsync(Guid executionId, CancellationToken cancellationToken = default);
}

internal sealed class IntegratorMonitoringService(
    MachineData data,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock) : IIntegratorMonitoringService
{
    private const int MaximumTake = 1000;

    private IApplicationDbContext Db => data.Db;

    public async Task<IntegratorSummaryDto> SummaryAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Read, cancellationToken);
        var since = clock.UtcNow.AddDays(-1);
        var groups = await Db.ActionGroups.AsNoTracking().Select(actionGroup => actionGroup.IsEnabled).ToListAsync(cancellationToken);
        var pending = await Db.ActionExecutions.CountAsync(
            execution => execution.Status == ActionExecutionStatus.Pending,
            cancellationToken);
        var running = await Db.ActionExecutions.CountAsync(
            execution => execution.Status == ActionExecutionStatus.Running,
            cancellationToken);
        var failed = await Db.ActionExecutions.CountAsync(
            execution => execution.Status == ActionExecutionStatus.Failed && execution.CreatedAtUtc >= since,
            cancellationToken);
        var succeeded = await Db.ActionExecutions.CountAsync(
            execution => execution.Status == ActionExecutionStatus.Succeeded && execution.CreatedAtUtc >= since,
            cancellationToken);
        var oldestPending = await Db.ActionExecutions
            .Where(execution => execution.Status == ActionExecutionStatus.Pending)
            .OrderBy(execution => execution.CreatedAtUtc)
            .Select(execution => (DateTimeOffset?)execution.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        return new IntegratorSummaryDto(
            groups.Count,
            groups.Count(isEnabled => isEnabled),
            pending,
            running,
            failed,
            succeeded,
            oldestPending);
    }

    public async Task<IReadOnlyList<ActionExecutionDto>> ExecutionsAsync(
        ActionExecutionFilter filter,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Read, cancellationToken);
        var query = Db.ActionExecutions.AsNoTracking().AsQueryable();
        if (filter.ActionGroupId is not null)
        {
            query = query.Where(execution => execution.ActionGroupId == filter.ActionGroupId);
        }
        if (filter.GatewayId is not null)
        {
            query = query.Where(execution => execution.EdgeGatewayId == filter.GatewayId);
        }
        if (filter.Status is not null)
        {
            query = query.Where(execution => execution.Status == filter.Status);
        }
        var take = Math.Clamp(filter.Take, 1, MaximumTake);
        var executions = await query
            .OrderByDescending(execution => execution.CreatedAtUtc)
            .ThenByDescending(execution => execution.Sequence)
            .Take(take)
            .ToListAsync(cancellationToken);
        return executions.Select(ToDto).ToList();
    }

    public async Task<IReadOnlyList<IntegratorEventDto>> EventLogAsync(
        IntegratorEventFilter filter,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Read, cancellationToken);
        var take = Math.Clamp(filter.Take, 1, MaximumTake);
        var query = Db.ActionExecutions.AsNoTracking().AsQueryable();
        if (filter.ActionGroupId is not null)
        {
            query = query.Where(execution => execution.ActionGroupId == filter.ActionGroupId);
        }
        if (filter.GatewayId is not null)
        {
            query = query.Where(execution => execution.EdgeGatewayId == filter.GatewayId);
        }
        if (filter.FromUtc is not null)
        {
            query = query.Where(execution => execution.CreatedAtUtc >= filter.FromUtc);
        }
        if (filter.ToUtc is not null)
        {
            query = query.Where(execution => execution.CreatedAtUtc <= filter.ToUtc);
        }
        // Each run gives up to two events, so the newest runs are read and the events are filtered afterwards.
        var runs = await query
            .OrderByDescending(execution => execution.CreatedAtUtc)
            .Take(MaximumTake * 4)
            .ToListAsync(cancellationToken);

        var events = new List<IntegratorEventDto>();
        foreach (var run in runs)
        {
            events.AddRange(EventsOf(run));
        }
        IEnumerable<IntegratorEventDto> selected = events;
        if (filter.Status is not null)
        {
            selected = selected.Where(logEvent => logEvent.Status == filter.Status);
        }
        if (!string.IsNullOrWhiteSpace(filter.Text))
        {
            var text = filter.Text.Trim();
            selected = selected.Where(logEvent =>
                logEvent.Description.Contains(text, StringComparison.OrdinalIgnoreCase)
                || logEvent.Event.Contains(text, StringComparison.OrdinalIgnoreCase)
                || logEvent.GroupCode.Contains(text, StringComparison.OrdinalIgnoreCase)
                || logEvent.ActionCode.Contains(text, StringComparison.OrdinalIgnoreCase));
        }
        selected = filter.OldestFirst
            ? selected.OrderBy(logEvent => logEvent.TimestampUtc)
            : selected.OrderByDescending(logEvent => logEvent.TimestampUtc);
        return selected.Take(take).ToList();
    }

    private static IEnumerable<IntegratorEventDto> EventsOf(ActionExecution run)
    {
        yield return new IntegratorEventDto(
            run.CreatedAtUtc,
            IntegratorEventStatus.Info,
            "Queued",
            run.GroupCode,
            run.ActionCode,
            $"Action {run.ActionCode} queued by {run.Trigger}"
                + (run.QueueName is null ? "." : $" in synchronization queue {run.QueueName}."),
            run.Id);
        switch (run.Status)
        {
            case ActionExecutionStatus.Succeeded:
                yield return new IntegratorEventDto(
                    run.CompletedAtUtc ?? run.CreatedAtUtc,
                    IntegratorEventStatus.Ok,
                    "Done",
                    run.GroupCode,
                    run.ActionCode,
                    run.Result is null ? $"Completed after {run.Attempts} attempt(s)." : run.Result,
                    run.Id);
                break;
            case ActionExecutionStatus.Failed:
                yield return new IntegratorEventDto(
                    run.CompletedAtUtc ?? run.CreatedAtUtc,
                    IntegratorEventStatus.Error,
                    "Failed",
                    run.GroupCode,
                    run.ActionCode,
                    $"Failed after {run.Attempts} attempt(s): {run.Error}",
                    run.Id);
                break;
            case ActionExecutionStatus.Abandoned:
                yield return new IntegratorEventDto(
                    run.CompletedAtUtc ?? run.CreatedAtUtc,
                    IntegratorEventStatus.Info,
                    "Dropped",
                    run.GroupCode,
                    run.ActionCode,
                    run.Error ?? "The run was dropped.",
                    run.Id);
                break;
            case ActionExecutionStatus.Pending when run.Attempts > 0 && run.Error is not null:
                yield return new IntegratorEventDto(
                    run.StartedAtUtc ?? run.CreatedAtUtc,
                    IntegratorEventStatus.Error,
                    "Attempt failed",
                    run.GroupCode,
                    run.ActionCode,
                    $"Attempt {run.Attempts} of {run.MaximumAttempts} failed, will retry: {run.Error}",
                    run.Id);
                break;
        }
    }

    public async Task<ActionQueueStatisticsDto> QueueStatisticsAsync(
        Guid? gatewayId,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Read, cancellationToken);
        var query = Db.ActionExecutions.AsNoTracking().AsQueryable();
        if (gatewayId is not null)
        {
            query = query.Where(execution => execution.EdgeGatewayId == gatewayId);
        }
        var runs = await query
            .Select(execution => new
            {
                execution.ActionGroupId,
                execution.GroupCode,
                execution.QueueName,
                execution.Status,
                execution.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        var byStatus = runs
            .GroupBy(run => run.Status)
            .OrderBy(statusGroup => statusGroup.Key)
            .Select(statusGroup => new ActionQueueStatusCountDto(statusGroup.Key, statusGroup.Count()))
            .ToList();

        var byQueue = runs
            .Where(run => run.Status is ActionExecutionStatus.Pending or ActionExecutionStatus.Running)
            .GroupBy(run => run.QueueName ?? string.Empty)
            .OrderBy(queueGroup => queueGroup.Key, StringComparer.OrdinalIgnoreCase)
            .Select(queueGroup =>
            {
                var pendingRuns = queueGroup.Where(run => run.Status == ActionExecutionStatus.Pending).ToList();
                return new ActionQueueDepthDto(
                    queueGroup.Key,
                    pendingRuns.Count,
                    queueGroup.Count(run => run.Status == ActionExecutionStatus.Running),
                    pendingRuns.Count == 0 ? null : pendingRuns.Min(run => run.CreatedAtUtc));
            })
            .ToList();

        var byGroup = runs
            .GroupBy(run => new { run.ActionGroupId, run.GroupCode })
            .Select(groupRuns => new ActionGroupQueueCountDto(
                groupRuns.Key.ActionGroupId,
                groupRuns.Key.GroupCode,
                groupRuns.Count(run => run.Status == ActionExecutionStatus.Pending),
                groupRuns.Count(run => run.Status == ActionExecutionStatus.Failed)))
            .Where(groupCount => groupCount.PendingCount > 0 || groupCount.FailedCount > 0)
            .OrderBy(groupCount => groupCount.GroupCode, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var lastAddedQuery = Db.ActionExecutions.AsNoTracking().AsQueryable();
        if (gatewayId is not null)
        {
            lastAddedQuery = lastAddedQuery.Where(execution => execution.EdgeGatewayId == gatewayId);
        }
        var lastAdded = await lastAddedQuery
            .OrderByDescending(execution => execution.CreatedAtUtc)
            .ThenByDescending(execution => execution.Sequence)
            .FirstOrDefaultAsync(cancellationToken);

        return new ActionQueueStatisticsDto(
            runs.Count,
            byStatus,
            byQueue,
            byGroup,
            lastAdded is null ? null : ToDto(lastAdded));
    }

    public async Task<ActionQueueBulkResultDto> RetryFailedAsync(
        ActionQueueScope scope,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Operate, cancellationToken);
        var query = ApplyScope(Db.ActionExecutions.AsQueryable(), scope.ActionGroupId, scope.GatewayId, scope.QueueName)
            .Where(execution => execution.Status == ActionExecutionStatus.Failed
                || execution.Status == ActionExecutionStatus.Abandoned);
        var runs = await query.ToListAsync(cancellationToken);
        var nowUtc = clock.UtcNow;
        foreach (var run in runs)
        {
            run.Requeue(nowUtc);
        }
        if (runs.Count > 0)
        {
            audit.Record(
                AuditAction.Updated,
                nameof(ActionExecution),
                "bulk",
                $"{guard.ActorName} retried {runs.Count} failed or cancelled action run(s)");
            await Db.SaveChangesAsync(cancellationToken);
        }
        return new ActionQueueBulkResultDto(runs.Count);
    }

    public async Task<ActionQueueBulkResultDto> PurgeAsync(
        PurgeActionQueueRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Operate, cancellationToken);
        if (!request.IncludeFinished && !request.IncludePending)
        {
            throw new ConflictException("Choose finished runs, waiting runs, or both.");
        }
        if (request.FinishedOlderThanMinutes < 0)
        {
            throw new ConflictException("The age cannot be negative.");
        }
        var finishedCutoff = clock.UtcNow.AddMinutes(-request.FinishedOlderThanMinutes);
        var scoped = ApplyScope(Db.ActionExecutions.AsQueryable(), request.ActionGroupId, request.GatewayId, request.QueueName);
        var candidates = await scoped
            .Where(execution => execution.Status != ActionExecutionStatus.Running)
            .ToListAsync(cancellationToken);

        var runsToRemove = candidates
            .Where(run => run.Status == ActionExecutionStatus.Pending
                ? request.IncludePending
                : request.IncludeFinished && (run.CompletedAtUtc ?? run.CreatedAtUtc) <= finishedCutoff)
            .ToList();
        if (runsToRemove.Count == 0)
        {
            return new ActionQueueBulkResultDto(0);
        }
        Db.ActionExecutions.RemoveRange(runsToRemove);
        audit.Record(
            AuditAction.Deleted,
            nameof(ActionExecution),
            "bulk",
            $"{guard.ActorName} removed {runsToRemove.Count} action run(s) from the queue");
        await Db.SaveChangesAsync(cancellationToken);
        return new ActionQueueBulkResultDto(runsToRemove.Count);
    }

    private static IQueryable<ActionExecution> ApplyScope(
        IQueryable<ActionExecution> query,
        Guid? actionGroupId,
        Guid? gatewayId,
        string? queueName)
    {
        if (actionGroupId is not null)
        {
            query = query.Where(execution => execution.ActionGroupId == actionGroupId);
        }
        if (gatewayId is not null)
        {
            query = query.Where(execution => execution.EdgeGatewayId == gatewayId);
        }
        if (!string.IsNullOrWhiteSpace(queueName))
        {
            query = query.Where(execution => execution.QueueName == queueName);
        }
        return query;
    }

    public async Task<ActionExecutionDto> RetryAsync(Guid executionId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Operate, cancellationToken);
        var execution = await LoadExecutionAsync(executionId, cancellationToken);
        if (execution.Status is not (ActionExecutionStatus.Failed or ActionExecutionStatus.Abandoned))
        {
            throw new ConflictException("Only a failed or abandoned run can be retried.");
        }
        execution.Requeue(clock.UtcNow);
        audit.Record(
            AuditAction.Updated,
            nameof(ActionExecution),
            execution.Id.ToString(),
            $"{guard.ActorName} retried action {execution.ActionCode} of group {execution.GroupCode}");
        await Db.SaveChangesAsync(cancellationToken);
        return ToDto(execution);
    }

    public async Task<ActionExecutionDto> AbandonAsync(Guid executionId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Operate, cancellationToken);
        var execution = await LoadExecutionAsync(executionId, cancellationToken);
        if (execution.Status != ActionExecutionStatus.Pending)
        {
            throw new ConflictException("Only a run that is waiting in the queue can be cancelled.");
        }
        execution.Abandon(clock.UtcNow, $"Cancelled by {guard.ActorName}.");
        audit.Record(
            AuditAction.Updated,
            nameof(ActionExecution),
            execution.Id.ToString(),
            $"{guard.ActorName} cancelled action {execution.ActionCode} of group {execution.GroupCode}");
        await Db.SaveChangesAsync(cancellationToken);
        return ToDto(execution);
    }

    private async Task<ActionExecution> LoadExecutionAsync(Guid executionId, CancellationToken cancellationToken)
    {
        var execution = await Db.ActionExecutions.FirstOrDefaultAsync(
            actionExecution => actionExecution.Id == executionId,
            cancellationToken);
        if (execution is null)
        {
            throw new NotFoundException("Action run", executionId);
        }
        return execution;
    }

    public async Task<IReadOnlyList<IntegratorNodeDto>> TreeAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Read, cancellationToken);
        var gateways = await Db.EdgeGateways.AsNoTracking().ToListAsync(cancellationToken);
        var gatewayStatuses = await Db.EdgeGatewayStatuses.AsNoTracking().ToDictionaryAsync(status => status.Id, cancellationToken);
        var connections = await data.ConnectionsWithDetails(tracking: false).ToListAsync(cancellationToken);
        var connectionStatuses = await Db.ConnectionStatuses.AsNoTracking().ToDictionaryAsync(status => status.Id, cancellationToken);
        var snapshots = await Db.TagSnapshots.AsNoTracking().ToDictionaryAsync(snapshot => snapshot.Id, cancellationToken);
        var groups = await Db.ActionGroups
            .AsNoTracking()
            .Include(actionGroup => actionGroup.Actions)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
        var states = await Db.ActionGroupStates.AsNoTracking().ToDictionaryAsync(state => state.Id, cancellationToken);
        var lastRunByAction = await LastRunStatusByActionAsync(cancellationToken);

        var gatewayNodes = new List<IntegratorNodeDto>();
        foreach (var gateway in gateways.OrderBy(edgeGateway => edgeGateway.Code))
        {
            var children = new List<IntegratorNodeDto>();
            foreach (var connection in connections.Where(machineConnection => machineConnection.EdgeGatewayId == gateway.Id)
                .OrderBy(machineConnection => machineConnection.Code))
            {
                children.Add(ConnectionNode(connection, connectionStatuses.GetValueOrDefault(connection.Id), snapshots));
            }
            foreach (var group in groups.Where(actionGroup => actionGroup.EdgeGatewayId == gateway.Id)
                .OrderBy(actionGroup => actionGroup.Code))
            {
                children.Add(ActionGroupNode(group, states.GetValueOrDefault(group.Id), lastRunByAction));
            }
            var gatewayStatus = gatewayStatuses.GetValueOrDefault(gateway.Id);
            var isOnline = gatewayStatus?.LastSeenAtUtc is { } lastSeen && clock.UtcNow - lastSeen < TimeSpan.FromSeconds(90);
            var statusText = "Offline";
            if (!gateway.IsEnabled)
            {
                statusText = "Disabled";
            }
            else if (isOnline)
            {
                statusText = "Online";
            }
            gatewayNodes.Add(new IntegratorNodeDto("Gateway", gateway.Id, gateway.Code, gateway.Name, statusText, children));
        }
        return gatewayNodes;
    }

    private static IntegratorNodeDto ConnectionNode(
        MachineConnection connection,
        ConnectionStatus? status,
        Dictionary<Guid, TagSnapshot> snapshots)
    {
        var pointNodesByGroup = new Dictionary<string, List<IntegratorNodeDto>>(StringComparer.OrdinalIgnoreCase);
        var ungroupedPoints = new List<IntegratorNodeDto>();
        foreach (var tag in connection.Tags.OrderBy(machineTag => machineTag.Code))
        {
            var snapshot = snapshots.GetValueOrDefault(tag.Id);
            var detail = snapshot?.Value ?? "no value";
            if (tag.EngineeringUnit is not null && snapshot?.Value is not null)
            {
                detail = detail + " " + tag.EngineeringUnit;
            }
            var pointStatus = "Unknown";
            if (!tag.IsEnabled)
            {
                pointStatus = "Disabled";
            }
            else if (snapshot is not null)
            {
                pointStatus = snapshot.Quality.ToString();
            }
            var pointNode = new IntegratorNodeDto("Point", tag.Id, tag.Code, detail, pointStatus, []);
            if (string.IsNullOrEmpty(tag.PointGroup))
            {
                ungroupedPoints.Add(pointNode);
                continue;
            }
            if (!pointNodesByGroup.TryGetValue(tag.PointGroup, out var pointsOfGroup))
            {
                pointsOfGroup = [];
                pointNodesByGroup[tag.PointGroup] = pointsOfGroup;
            }
            pointsOfGroup.Add(pointNode);
        }

        var children = new List<IntegratorNodeDto>();
        foreach (var (groupName, pointNodes) in pointNodesByGroup.OrderBy(pair => pair.Key))
        {
            children.Add(new IntegratorNodeDto(
                "PointGroup",
                Guid.Empty,
                groupName,
                $"{pointNodes.Count} point(s)",
                "Info",
                pointNodes));
        }
        children.AddRange(ungroupedPoints);

        var connectionStatus = "Disabled";
        if (connection.IsEnabled)
        {
            connectionStatus = (status?.State ?? ConnectionState.Unknown).ToString();
        }
        return new IntegratorNodeDto(
            "Connection",
            connection.Id,
            connection.Code,
            $"{connection.Protocol} {connection.Endpoint}",
            connectionStatus,
            children);
    }

    private static IntegratorNodeDto ActionGroupNode(
        ActionGroup group,
        ActionGroupState? state,
        Dictionary<Guid, ActionExecutionStatus> lastRunByAction)
    {
        var actionNodes = new List<IntegratorNodeDto>();
        foreach (var action in group.Actions.OrderBy(actionDefinition => actionDefinition.Sequence))
        {
            var actionStatus = "NeverRun";
            if (!action.IsEnabled)
            {
                actionStatus = "Disabled";
            }
            else if (lastRunByAction.TryGetValue(action.Id, out var lastStatus))
            {
                actionStatus = lastStatus.ToString();
            }
            actionNodes.Add(new IntegratorNodeDto("Action", action.Id, action.Code, action.Type.ToString(), actionStatus, []));
        }
        var groupStatus = "Idle";
        if (!group.IsEnabled)
        {
            groupStatus = "Disabled";
        }
        else if (state?.LastConditionError is not null)
        {
            groupStatus = "ConditionError";
        }
        else if (state?.LastTriggeredAtUtc is not null)
        {
            groupStatus = "Active";
        }
        return new IntegratorNodeDto(
            "ActionGroup",
            group.Id,
            group.Code,
            IntegratorConfigurationService.DescribeTriggers(group),
            groupStatus,
            actionNodes);
    }

    private async Task<Dictionary<Guid, ActionExecutionStatus>> LastRunStatusByActionAsync(CancellationToken cancellationToken)
    {
        // The latest run of each action, from the live window only.
        var recentRuns = await Db.ActionExecutions
            .AsNoTracking()
            .OrderByDescending(execution => execution.CreatedAtUtc)
            .Take(5000)
            .Select(execution => new { execution.ActionId, execution.Status })
            .ToListAsync(cancellationToken);
        var lastStatusByAction = new Dictionary<Guid, ActionExecutionStatus>();
        foreach (var run in recentRuns)
        {
            lastStatusByAction.TryAdd(run.ActionId, run.Status);
        }
        return lastStatusByAction;
    }

    private static ActionExecutionDto ToDto(ActionExecution execution)
    {
        return new ActionExecutionDto(
            execution.Id,
            execution.ActionGroupId,
            execution.GroupCode,
            execution.ActionId,
            execution.ActionCode,
            execution.Trigger,
            execution.QueueName,
            execution.IsPersistent,
            execution.Status,
            execution.Attempts,
            execution.MaximumAttempts,
            execution.CreatedAtUtc,
            execution.NextAttemptAtUtc,
            execution.StartedAtUtc,
            execution.CompletedAtUtc,
            execution.Error,
            execution.Result);
    }
}
