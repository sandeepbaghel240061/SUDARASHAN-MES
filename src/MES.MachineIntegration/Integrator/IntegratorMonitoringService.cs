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
