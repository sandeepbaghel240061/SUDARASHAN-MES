using MES.Domain.Machines;
using MES.MachineIntegration.Integrator;

namespace MES.API.Endpoints;

public sealed record DuplicateActionGroupRequest(string NewCode);

/// <summary>
/// Machine Integrator: action groups (points, triggers, actions), the formula editor, import and export, and the
/// monitoring of the action queue. Permissions are the machine permissions: read to look, configure to change,
/// operate to run, retry or cancel.
/// </summary>
internal static class IntegratorEndpoints
{
    public static RouteGroupBuilder MapIntegratorEndpoints(this RouteGroupBuilder api)
    {
        var integrator = api.MapGroup("/integrator");
        MapConfiguration(integrator.MapGroup("").WithTags("Machine Integrator: configuration"));
        MapMonitoring(integrator.MapGroup("").WithTags("Machine Integrator: monitoring"));
        return api;
    }

    private static void MapConfiguration(RouteGroupBuilder group)
    {
        group.MapGet(
            "/gateways/{gatewayId:guid}/points",
            (Guid gatewayId, IIntegratorConfigurationService service, CancellationToken cancellationToken)
                => service.PointsAsync(gatewayId, cancellationToken))
            .WithSummary("The points of a gateway that can be added to its action groups, with their aliases.");

        group.MapGet(
            "/action-groups",
            (Guid? gatewayId, IIntegratorConfigurationService service, CancellationToken cancellationToken)
                => service.ActionGroupsAsync(gatewayId, cancellationToken));
        group.MapGet(
            "/action-groups/{id:guid}",
            (Guid id, IIntegratorConfigurationService service, CancellationToken cancellationToken)
                => service.GetActionGroupAsync(id, cancellationToken));
        group.MapPost(
            "/action-groups",
            (ActionGroupRequest request, IIntegratorConfigurationService service, CancellationToken cancellationToken)
                => service.CreateActionGroupAsync(request, cancellationToken));
        group.MapPut(
            "/action-groups/{id:guid}",
            (Guid id, ActionGroupRequest request, IIntegratorConfigurationService service, CancellationToken cancellationToken)
                => service.UpdateActionGroupAsync(id, request, cancellationToken));
        group.MapPost(
            "/action-groups/{id:guid}/active",
            (Guid id, ActiveRequest request, IIntegratorConfigurationService service, CancellationToken cancellationToken)
                => service.SetActionGroupEnabledAsync(id, request.Active, cancellationToken));
        group.MapPost(
            "/action-groups/{id:guid}/duplicate",
            (Guid id, DuplicateActionGroupRequest request, IIntegratorConfigurationService service, CancellationToken cancellationToken)
                => service.DuplicateActionGroupAsync(id, request.NewCode, cancellationToken))
            .WithSummary("Copies an action group with its points, triggers and actions. The copy is switched off.");
        group.MapDelete(
            "/action-groups/{id:guid}",
            async (Guid id, IIntegratorConfigurationService service, CancellationToken cancellationToken) =>
            {
                await service.DeleteActionGroupAsync(id, cancellationToken);
                return Results.NoContent();
            });

        group.MapPost(
            "/action-groups/{id:guid}/actions",
            (Guid id, ActionRequest request, IIntegratorConfigurationService service, CancellationToken cancellationToken)
                => service.AddActionAsync(id, request, cancellationToken));
        group.MapPut(
            "/action-groups/{id:guid}/actions/{actionId:guid}",
            (
                Guid id,
                Guid actionId,
                ActionRequest request,
                IIntegratorConfigurationService service,
                CancellationToken cancellationToken) => service.UpdateActionAsync(id, actionId, request, cancellationToken));
        group.MapDelete(
            "/action-groups/{id:guid}/actions/{actionId:guid}",
            (Guid id, Guid actionId, IIntegratorConfigurationService service, CancellationToken cancellationToken)
                => service.RemoveActionAsync(id, actionId, cancellationToken));

        group.MapPost(
            "/formulas/test",
            (TestFormulaRequest request, IIntegratorConfigurationService service, CancellationToken cancellationToken)
                => service.TestFormulaAsync(request, cancellationToken))
            .WithSummary("Checks a formula and calculates it with the current point values or the values given in the request.");

        group.MapGet(
            "/gateways/{gatewayId:guid}/export",
            (Guid gatewayId, IIntegratorConfigurationService service, CancellationToken cancellationToken)
                => service.ExportAsync(gatewayId, cancellationToken))
            .WithSummary("Exports all action groups of a gateway as a JSON document.");
        group.MapPost(
            "/gateways/{gatewayId:guid}/import",
            (
                Guid gatewayId,
                ActionGroupExportDocument document,
                IIntegratorConfigurationService service,
                CancellationToken cancellationToken) => service.ImportAsync(gatewayId, document, cancellationToken))
            .WithSummary("Imports action groups. Imported groups start switched off; groups whose code exists are skipped.");

        group.MapPost(
            "/gateways/{gatewayId:guid}/refresh",
            async (Guid gatewayId, IIntegratorConfigurationService service, CancellationToken cancellationToken) =>
            {
                var triggered = await service.RefreshGatewayAsync(gatewayId, cancellationToken);
                return Results.Ok(new { groupsTriggered = triggered });
            })
            .WithSummary("Refreshes the runtime configuration of a gateway and triggers its 'run on refresh' action groups.");
        group.MapPost(
            "/action-groups/{id:guid}/run",
            async (Guid id, IIntegratorConfigurationService service, CancellationToken cancellationToken) =>
            {
                var queued = await service.RunActionGroupAsync(id, cancellationToken);
                return Results.Ok(new { runsQueued = queued });
            })
            .WithSummary("Runs an action group once with the current point values.");
    }

    private static void MapMonitoring(RouteGroupBuilder group)
    {
        group.MapGet(
            "/summary",
            (IIntegratorMonitoringService service, CancellationToken cancellationToken) => service.SummaryAsync(cancellationToken));
        group.MapGet(
            "/tree",
            (IIntegratorMonitoringService service, CancellationToken cancellationToken) => service.TreeAsync(cancellationToken))
            .WithSummary("Gateways, connections, point groups, points, action groups and actions with their status.");
        group.MapGet(
            "/executions",
            (
                Guid? actionGroupId,
                Guid? gatewayId,
                ActionExecutionStatus? status,
                int? take,
                IIntegratorMonitoringService service,
                CancellationToken cancellationToken) => service.ExecutionsAsync(
                    new ActionExecutionFilter(actionGroupId, gatewayId, status, take ?? 200),
                    cancellationToken));
        group.MapGet(
            "/events",
            (
                Guid? actionGroupId,
                Guid? gatewayId,
                IntegratorEventStatus? status,
                string? text,
                DateTimeOffset? fromUtc,
                DateTimeOffset? toUtc,
                bool? oldestFirst,
                int? take,
                IIntegratorMonitoringService service,
                CancellationToken cancellationToken) => service.EventLogAsync(
                    new IntegratorEventFilter(
                        actionGroupId,
                        gatewayId,
                        status,
                        text,
                        fromUtc,
                        toUtc,
                        oldestFirst ?? false,
                        take ?? 200),
                    cancellationToken))
            .WithSummary("Event log of the action groups (status, event, time, description), searchable and filterable.");
        group.MapGet(
            "/executions/statistics",
            (Guid? gatewayId, IIntegratorMonitoringService service, CancellationToken cancellationToken)
                => service.QueueStatisticsAsync(gatewayId, cancellationToken))
            .WithSummary("Counts of action runs per status, queue and group, and the run added last.");
        group.MapPost(
            "/executions/retry-failed",
            (ActionQueueScope scope, IIntegratorMonitoringService service, CancellationToken cancellationToken)
                => service.RetryFailedAsync(scope, cancellationToken));
        group.MapPost(
            "/executions/purge",
            (PurgeActionQueueRequest request, IIntegratorMonitoringService service, CancellationToken cancellationToken)
                => service.PurgeAsync(request, cancellationToken));
        group.MapPost(
            "/executions/{id:guid}/retry",
            (Guid id, IIntegratorMonitoringService service, CancellationToken cancellationToken)
                => service.RetryAsync(id, cancellationToken));
        group.MapPost(
            "/executions/{id:guid}/cancel",
            (Guid id, IIntegratorMonitoringService service, CancellationToken cancellationToken)
                => service.AbandonAsync(id, cancellationToken));
    }
}
