using MES.Application.Abstractions;
using MES.Domain.Machines;
using MES.MachineIntegration.Edge;
using MES.MachineIntegration.Services;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MES.MachineIntegration.Integrator;

/// <summary>
/// The MES side of the Machine Integrator client (an edge gateway that runs its own action groups): it hands the
/// action groups to the client, stores the history of the runs the client reports, and carries out the actions the
/// client cannot do next to the machines (starting a process, raising an Andon call).
/// </summary>
internal sealed class EdgeIntegratorSync(
    MachineData data,
    ActionRunner runner,
    IClock clock,
    ILogger<EdgeIntegratorSync> logger)
{
    private IApplicationDbContext Db => data.Db;

    /// <summary>The enabled action groups of a gateway in the form the client needs.</summary>
    public async Task<IReadOnlyList<EdgeActionGroupDefinition>> BuildDefinitionsAsync(
        Guid gatewayId,
        IReadOnlyList<MachineConnection> connections,
        CancellationToken cancellationToken)
    {
        var groups = await Db.ActionGroups
            .AsNoTracking()
            .Include(actionGroup => actionGroup.Points)
            .Include(actionGroup => actionGroup.Actions)
            .AsSplitQuery()
            .Where(actionGroup => actionGroup.EdgeGatewayId == gatewayId && actionGroup.IsEnabled)
            .OrderBy(actionGroup => actionGroup.Code)
            .ToListAsync(cancellationToken);
        var index = new PointIndex(connections);

        var definitions = new List<EdgeActionGroupDefinition>();
        foreach (var group in groups)
        {
            var points = new List<EdgeActionPoint>();
            foreach (var groupPoint in group.Points)
            {
                var point = index.ByTagId(groupPoint.TagId);
                if (point is null)
                {
                    continue;
                }
                points.Add(new EdgeActionPoint(point.Tag.Id, point.Alias, point.Tag.DataType, groupPoint.IsTrigger));
            }
            var actions = new List<EdgeActionDefinition>();
            foreach (var action in group.Actions.Where(actionDefinition => actionDefinition.IsEnabled)
                .OrderBy(actionDefinition => actionDefinition.Sequence)
                .ThenBy(actionDefinition => actionDefinition.Code))
            {
                actions.Add(new EdgeActionDefinition(
                    action.Id,
                    action.Code,
                    action.Sequence,
                    action.Type,
                    action.SynchronizationQueue,
                    action.IsPersistent,
                    action.MaximumAttempts,
                    action.RetryDelaySeconds,
                    action.ParametersJson));
            }
            if (actions.Count == 0)
            {
                continue;
            }
            definitions.Add(new EdgeActionGroupDefinition(
                group.Id,
                group.Code,
                group.ExecuteOnStartup,
                group.ExecuteOnShutdown,
                group.ExecuteOnRefresh,
                group.IntervalSeconds,
                group.IntervalCondition,
                group.ExecuteOnPointChange,
                group.ChangeCondition,
                points,
                actions));
        }
        return definitions;
    }

    /// <summary>Adds the finished runs the client reported to the history. Runs that are already known are skipped.</summary>
    public async Task RecordRunReportsAsync(
        Guid gatewayId,
        IReadOnlyList<EdgeActionRunReport> reports,
        CancellationToken cancellationToken)
    {
        if (reports.Count == 0)
        {
            return;
        }
        var runIds = reports.Select(report => report.RunId).ToList();
        var knownRunIds = (await Db.ActionExecutions
            .AsNoTracking()
            .Where(execution => runIds.Contains(execution.Id))
            .Select(execution => execution.Id)
            .ToListAsync(cancellationToken)).ToHashSet();
        foreach (var report in reports)
        {
            if (knownRunIds.Contains(report.RunId))
            {
                continue;
            }
            Db.ActionExecutions.Add(ToHistoryRow(gatewayId, report));
        }
    }

    private static ActionExecution ToHistoryRow(Guid gatewayId, EdgeActionRunReport report)
    {
        return ActionExecution.FromEdgeReport(
            report.RunId,
            gatewayId,
            report.GroupId,
            report.ActionId,
            report.ActionCode,
            report.GroupCode,
            report.Sequence,
            report.Trigger,
            report.TriggerTagId,
            report.QueueName,
            report.IsPersistent,
            report.MaximumAttempts,
            report.SnapshotJson,
            report.Status,
            report.Attempts,
            report.CreatedAtUtc,
            report.StartedAtUtc,
            report.CompletedAtUtc,
            report.Error,
            report.Result);
    }

    /// <summary>
    /// Carries out actions for the client. A run that already succeeded is not carried out again: its stored result is
    /// returned, so a client that did not get the answer can ask again safely.
    /// </summary>
    public async Task<IReadOnlyList<EdgeForwardedActionResult>> RunForwardedActionsAsync(
        Guid gatewayId,
        IReadOnlyList<EdgeForwardedAction> forwardedActions,
        CancellationToken cancellationToken)
    {
        var results = new List<EdgeForwardedActionResult>();
        if (forwardedActions.Count == 0)
        {
            return results;
        }
        var gateway = await Db.EdgeGateways.AsNoTracking().FirstAsync(
            edgeGateway => edgeGateway.Id == gatewayId,
            cancellationToken);
        foreach (var forwardedAction in forwardedActions)
        {
            results.Add(await RunForwardedActionAsync(gateway, forwardedAction, cancellationToken));
        }
        return results;
    }

    private async Task<EdgeForwardedActionResult> RunForwardedActionAsync(
        EdgeGateway gateway,
        EdgeForwardedAction forwardedAction,
        CancellationToken cancellationToken)
    {
        var existingRun = await Db.ActionExecutions
            .AsNoTracking()
            .FirstOrDefaultAsync(execution => execution.Id == forwardedAction.RunId, cancellationToken);
        if (existingRun is not null)
        {
            return new EdgeForwardedActionResult(
                forwardedAction.RunId,
                existingRun.Status == ActionExecutionStatus.Succeeded,
                existingRun.Error,
                existingRun.Result);
        }

        var group = await Db.ActionGroups
            .AsNoTracking()
            .Include(actionGroup => actionGroup.Actions)
            .FirstOrDefaultAsync(
                actionGroup => actionGroup.Id == forwardedAction.GroupId && actionGroup.EdgeGatewayId == gateway.Id,
                cancellationToken);
        var action = group?.Actions.FirstOrDefault(actionDefinition => actionDefinition.Id == forwardedAction.ActionId);
        if (group is null || action is null)
        {
            return new EdgeForwardedActionResult(
                forwardedAction.RunId,
                false,
                "The action no longer exists in the MES.",
                null);
        }
        if (action.Type is not (ActionType.InvokeProcess or ActionType.RaiseAndon))
        {
            return new EdgeForwardedActionResult(
                forwardedAction.RunId,
                false,
                $"Actions of type {action.Type} are carried out by the client and cannot be forwarded.",
                null);
        }

        var attemptTime = clock.UtcNow;
        var attempt = new ActionExecution(
            gateway.Id,
            group.Id,
            action.Id,
            action.Code,
            group.Code,
            forwardedAction.Sequence,
            forwardedAction.Trigger,
            forwardedAction.TriggerTagId,
            forwardedAction.QueueName,
            forwardedAction.IsPersistent,
            forwardedAction.MaximumAttempts,
            forwardedAction.SnapshotJson,
            forwardedAction.CreatedAtUtc);
        attempt.Start(attemptTime);
        try
        {
            var outcome = await runner.RunAsync(attempt, action, gateway, cancellationToken);
            // The run is stored together with whatever the action added (for example the Andon call), once.
            Db.ActionExecutions.Add(ActionExecution.FromEdgeReport(
                forwardedAction.RunId,
                gateway.Id,
                group.Id,
                action.Id,
                action.Code,
                group.Code,
                forwardedAction.Sequence,
                forwardedAction.Trigger,
                forwardedAction.TriggerTagId,
                forwardedAction.QueueName,
                forwardedAction.IsPersistent,
                forwardedAction.MaximumAttempts,
                forwardedAction.SnapshotJson,
                ActionExecutionStatus.Succeeded,
                1,
                forwardedAction.CreatedAtUtc,
                attemptTime,
                clock.UtcNow,
                null,
                outcome));
            await Db.SaveChangesAsync(cancellationToken);
            return new EdgeForwardedActionResult(forwardedAction.RunId, true, null, outcome);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                exception,
                "Forwarded action {Action} of group {Group} failed for gateway {Gateway}.",
                action.Code,
                group.Code,
                gateway.Code);
            return new EdgeForwardedActionResult(forwardedAction.RunId, false, exception.Message, null);
        }
    }
}
