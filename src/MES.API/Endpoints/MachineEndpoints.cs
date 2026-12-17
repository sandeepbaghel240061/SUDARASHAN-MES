using MES.Domain.Machines;
using MES.MachineIntegration.Services;
using MES.Notification;

namespace MES.API.Endpoints;

/// <summary>Machine integration (configuration, live monitoring, alarms, writes), Andon and in-app notifications.</summary>
internal static class MachineEndpoints
{
    public static RouteGroupBuilder MapMachineEndpoints(this RouteGroupBuilder api)
    {
        var machines = api.MapGroup("/machines");
        MapConfiguration(machines.MapGroup("").WithTags("Machines: configuration"));
        MapMonitoring(machines.MapGroup("").WithTags("Machines: monitoring"));
        MapAndon(api.MapGroup("/andon").WithTags("Andon"));
        MapNotifications(api.MapGroup("/notifications").WithTags("Notifications"));
        return api;
    }

    private static void MapConfiguration(RouteGroupBuilder group)
    {
        group
            .MapGet(
                "/protocols",
                (IMachineConfigurationService configurationService, CancellationToken cancellationToken)
                    => configurationService.ProtocolsAsync(cancellationToken))
            .WithSummary("Supported machine protocols. Protocols marked as planned cannot be configured yet.");
        group.MapGet(
            "/options",
            (Guid? plantId, IMachineConfigurationService configurationService, CancellationToken cancellationToken)
                => configurationService.MachinesAsync(plantId, cancellationToken));

        group.MapGet(
            "/gateways",
            (Guid? plantId, IMachineConfigurationService configurationService, CancellationToken cancellationToken)
                => configurationService.GatewaysAsync(plantId, cancellationToken));
        group.MapGet(
            "/gateways/{id:guid}",
            (Guid id, IMachineConfigurationService configurationService, CancellationToken cancellationToken)
                => configurationService.GetGatewayAsync(id, cancellationToken));
        group.MapPost(
            "/gateways",
            (GatewayRequest request, IMachineConfigurationService configurationService, CancellationToken cancellationToken)
                => configurationService.CreateGatewayAsync(request, cancellationToken));
        group.MapPut(
            "/gateways/{id:guid}",
            (
                Guid id,
                GatewayRequest request,
                IMachineConfigurationService configurationService,
                CancellationToken cancellationToken) => configurationService.UpdateGatewayAsync(id, request, cancellationToken));
        group.MapPost(
            "/gateways/{id:guid}/active",
            (
                Guid id,
                ActiveRequest request,
                IMachineConfigurationService configurationService,
                CancellationToken cancellationToken) => configurationService.SetGatewayEnabledAsync(id, request.Active, cancellationToken));
        group
            .MapPost(
                "/gateways/{id:guid}/key",
                (Guid id, IMachineConfigurationService configurationService, CancellationToken cancellationToken)
                    => configurationService.IssueGatewayKeyAsync(id, cancellationToken))
            .WithSummary("Issue a new gateway key. It is shown only once; the previous key stops working at once.");

        group.MapGet(
            "/connections",
            (
                Guid? gatewayId,
                Guid? machineId,
                IMachineConfigurationService configurationService,
                CancellationToken cancellationToken) => configurationService.ConnectionsAsync(gatewayId, machineId, cancellationToken));
        group.MapGet(
            "/connections/{id:guid}",
            (Guid id, IMachineConfigurationService configurationService, CancellationToken cancellationToken)
                => configurationService.GetConnectionAsync(id, cancellationToken));
        group.MapPost(
            "/connections",
            (ConnectionRequest request, IMachineConfigurationService configurationService, CancellationToken cancellationToken)
                => configurationService.CreateConnectionAsync(request, cancellationToken));
        group.MapPut(
            "/connections/{id:guid}",
            (
                Guid id,
                ConnectionRequest request,
                IMachineConfigurationService configurationService,
                CancellationToken cancellationToken) => configurationService.UpdateConnectionAsync(id, request, cancellationToken));
        group.MapPost(
            "/connections/{id:guid}/active",
            (
                Guid id,
                ActiveRequest request,
                IMachineConfigurationService configurationService,
                CancellationToken cancellationToken) => configurationService.SetConnectionEnabledAsync(id, request.Active, cancellationToken));
        group.MapDelete(
            "/connections/{id:guid}",
            async (Guid id, IMachineConfigurationService configurationService, CancellationToken cancellationToken) =>
            {
                await configurationService.DeleteConnectionAsync(id, cancellationToken);
                return Results.NoContent();
            });

        group.MapPost(
            "/connections/{id:guid}/tags",
            (
                Guid id,
                TagRequest request,
                IMachineConfigurationService configurationService,
                CancellationToken cancellationToken) => configurationService.AddTagAsync(id, request, cancellationToken));
        group.MapPut(
            "/connections/{id:guid}/tags/{tagId:guid}",
            (
                Guid id,
                Guid tagId,
                TagRequest request,
                IMachineConfigurationService configurationService,
                CancellationToken cancellationToken) => configurationService.UpdateTagAsync(id, tagId, request, cancellationToken));
        group.MapDelete(
            "/connections/{id:guid}/tags/{tagId:guid}",
            (
                Guid id,
                Guid tagId,
                IMachineConfigurationService configurationService,
                CancellationToken cancellationToken) => configurationService.RemoveTagAsync(id, tagId, cancellationToken));

        group.MapPost(
            "/connections/{id:guid}/alarm-rules",
            (
                Guid id,
                AlarmRuleRequest request,
                IMachineConfigurationService configurationService,
                CancellationToken cancellationToken) => configurationService.AddAlarmRuleAsync(id, request, cancellationToken));
        group.MapPut(
            "/connections/{id:guid}/alarm-rules/{ruleId:guid}",
            (
                Guid id,
                Guid ruleId,
                AlarmRuleRequest request,
                IMachineConfigurationService configurationService,
                CancellationToken cancellationToken) => configurationService.UpdateAlarmRuleAsync(id, ruleId, request, cancellationToken));
        group.MapDelete(
            "/connections/{id:guid}/alarm-rules/{ruleId:guid}",
            (
                Guid id,
                Guid ruleId,
                IMachineConfigurationService configurationService,
                CancellationToken cancellationToken) => configurationService.RemoveAlarmRuleAsync(id, ruleId, cancellationToken));

        group.MapPost(
            "/connections/{id:guid}/handshakes",
            (
                Guid id,
                HandshakeRequest request,
                IMachineConfigurationService configurationService,
                CancellationToken cancellationToken) => configurationService.AddHandshakeAsync(id, request, cancellationToken));
        group.MapPut(
            "/connections/{id:guid}/handshakes/{handshakeId:guid}",
            (
                Guid id,
                Guid handshakeId,
                HandshakeRequest request,
                IMachineConfigurationService configurationService,
                CancellationToken cancellationToken) => configurationService.UpdateHandshakeAsync(id, handshakeId, request, cancellationToken));
        group.MapDelete(
            "/connections/{id:guid}/handshakes/{handshakeId:guid}",
            (
                Guid id,
                Guid handshakeId,
                IMachineConfigurationService configurationService,
                CancellationToken cancellationToken) => configurationService.RemoveHandshakeAsync(id, handshakeId, cancellationToken));
    }

    private static void MapMonitoring(RouteGroupBuilder group)
    {
        group
            .MapGet(
                "/overview",
                (
                    Guid? plantId,
                    Guid? lineId,
                    IMachineMonitoringService monitoringService,
                    CancellationToken cancellationToken) => monitoringService.OverviewAsync(plantId, lineId, cancellationToken))
            .WithSummary("Live state, running operation, counts and active alarms of every connected machine.");
        group.MapGet(
            "/{machineId:guid}",
            (Guid machineId, IMachineMonitoringService monitoringService, CancellationToken cancellationToken)
                => monitoringService.MachineAsync(machineId, cancellationToken));
        group
            .MapGet(
                "/tags/{tagId:guid}/history",
                (
                    Guid tagId,
                    DateTimeOffset? from,
                    DateTimeOffset? to,
                    int? maximumPoints,
                    IMachineMonitoringService monitoringService,
                    CancellationToken cancellationToken) =>
                {
                    var toUtc = to ?? DateTimeOffset.UtcNow;
                    var fromUtc = from ?? toUtc.AddHours(-8);
                    return monitoringService.TagHistoryAsync(tagId, fromUtc, toUtc, maximumPoints ?? 2000, cancellationToken);
                })
            .WithSummary("Tag history. Recent values come from the production database, older ones from the historical database.");
        group
            .MapPost(
                "/tags/{tagId:guid}/write",
                (
                    Guid tagId,
                    WriteTagRequest request,
                    IMachineMonitoringService monitoringService,
                    CancellationToken cancellationToken) => monitoringService.WriteTagAsync(tagId, request, cancellationToken))
            .WithSummary("Queue a value for a writable tag (machines.operate). It expires if the gateway does not write it in time.");

        group.MapGet(
            "/alarms",
            (
                Guid? machineId,
                bool? activeOnly,
                int? take,
                IMachineMonitoringService monitoringService,
                CancellationToken cancellationToken)
                => monitoringService.AlarmsAsync(new AlarmFilter(machineId, activeOnly ?? false, take ?? 200), cancellationToken));
        group.MapPost(
            "/alarms/{alarmId:guid}/acknowledge",
            (Guid alarmId, IMachineMonitoringService monitoringService, CancellationToken cancellationToken)
                => monitoringService.AcknowledgeAlarmAsync(alarmId, cancellationToken));
        group.MapGet(
            "/events",
            (
                Guid? machineId,
                MachineEventKind? kind,
                int? take,
                IMachineMonitoringService monitoringService,
                CancellationToken cancellationToken) => monitoringService.EventsAsync(machineId, kind, take ?? 200, cancellationToken));
    }

    private static void MapAndon(RouteGroupBuilder group)
    {
        group.MapGet(
            "/lines",
            (IAndonService andonService, CancellationToken cancellationToken) => andonService.LinesAsync(cancellationToken));
        group.MapGet(
            "/calls",
            (
                Guid? plantId,
                Guid? lineId,
                bool? openOnly,
                int? take,
                IAndonService andonService,
                CancellationToken cancellationToken)
                => andonService.CallsAsync(new AndonFilter(plantId, lineId, openOnly ?? true, take ?? 200), cancellationToken));
        group.MapGet(
            "/calls/{id:guid}",
            (Guid id, IAndonService andonService, CancellationToken cancellationToken) => andonService.GetCallAsync(id, cancellationToken));
        group
            .MapPost(
                "/calls",
                (RaiseAndonRequest request, IAndonService andonService, CancellationToken cancellationToken)
                    => andonService.RaiseAsync(request, cancellationToken))
            .WithSummary("Raise an Andon call. The first responder is notified at once; unacknowledged calls escalate.");
        group.MapPost(
            "/calls/{id:guid}/acknowledge",
            (Guid id, IAndonService andonService, CancellationToken cancellationToken)
                => andonService.AcknowledgeAsync(id, cancellationToken));
        group.MapPost(
            "/calls/{id:guid}/resolve",
            (
                Guid id,
                ResolveAndonRequest request,
                IAndonService andonService,
                CancellationToken cancellationToken) => andonService.ResolveAsync(id, request, cancellationToken));
        group
            .MapGet(
                "/board/{lineId:guid}",
                (Guid lineId, IAndonService andonService, CancellationToken cancellationToken)
                    => andonService.BoardAsync(lineId, cancellationToken))
            .WithSummary("Andon board of a line for the current shift: target and actual, rejects, downtime, OEE, open calls.");
        group.MapGet(
            "/rules",
            (IAndonService andonService, CancellationToken cancellationToken) => andonService.RulesAsync(cancellationToken));
        group.MapPost(
            "/rules",
            (AndonRuleRequest request, IAndonService andonService, CancellationToken cancellationToken)
                => andonService.CreateRuleAsync(request, cancellationToken));
        group.MapPut(
            "/rules/{id:guid}",
            (
                Guid id,
                AndonRuleRequest request,
                IAndonService andonService,
                CancellationToken cancellationToken) => andonService.UpdateRuleAsync(id, request, cancellationToken));
    }

    private static void MapNotifications(RouteGroupBuilder group)
    {
        group.MapGet(
            "",
            (bool? unreadOnly, int? take, INotificationService notificationService, CancellationToken cancellationToken)
                => notificationService.MineAsync(unreadOnly ?? false, take ?? 50, cancellationToken));
        group.MapGet(
            "/unread-count",
            async (INotificationService notificationService, CancellationToken cancellationToken) =>
            {
                var unreadCount = await notificationService.UnreadCountAsync(cancellationToken);
                return new { Count = unreadCount };
            });
        group.MapPost(
            "/{id:guid}/read",
            async (Guid id, INotificationService notificationService, CancellationToken cancellationToken) =>
            {
                await notificationService.MarkReadAsync(id, cancellationToken);
                return Results.NoContent();
            });
        group.MapPost(
            "/read-all",
            async (INotificationService notificationService, CancellationToken cancellationToken) =>
            {
                var markedCount = await notificationService.MarkAllReadAsync(cancellationToken);
                return new { Count = markedCount };
            });
    }
}
