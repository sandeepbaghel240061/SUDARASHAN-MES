using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Common;
using MES.Domain.Machines;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MES.MachineIntegration.Services;

public interface IMachineConfigurationService
{
    Task<IReadOnlyList<ProtocolDto>> ProtocolsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MachineOptionDto>> MachinesAsync(Guid? plantId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<GatewayDto>> GatewaysAsync(Guid? plantId, CancellationToken cancellationToken = default);
    Task<GatewayDto> GetGatewayAsync(Guid gatewayId, CancellationToken cancellationToken = default);
    Task<GatewayDto> CreateGatewayAsync(GatewayRequest request, CancellationToken cancellationToken = default);
    Task<GatewayDto> UpdateGatewayAsync(Guid gatewayId, GatewayRequest request, CancellationToken cancellationToken = default);
    Task<GatewayDto> SetGatewayEnabledAsync(Guid gatewayId, bool enabled, CancellationToken cancellationToken = default);
    /// <summary>Issues a new key (the previous key stops working at once). The key is returned only here.</summary>
    Task<GatewayKeyDto> IssueGatewayKeyAsync(Guid gatewayId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ConnectionSummaryDto>> ConnectionsAsync(
        Guid? gatewayId,
        Guid? machineId,
        CancellationToken cancellationToken = default);

    Task<ConnectionDto> GetConnectionAsync(Guid connectionId, CancellationToken cancellationToken = default);
    Task<ConnectionDto> CreateConnectionAsync(ConnectionRequest request, CancellationToken cancellationToken = default);
    Task<ConnectionDto> UpdateConnectionAsync(Guid connectionId, ConnectionRequest request, CancellationToken cancellationToken = default);
    Task<ConnectionDto> SetConnectionEnabledAsync(Guid connectionId, bool enabled, CancellationToken cancellationToken = default);
    Task DeleteConnectionAsync(Guid connectionId, CancellationToken cancellationToken = default);

    Task<ConnectionDto> AddTagAsync(Guid connectionId, TagRequest request, CancellationToken cancellationToken = default);
    Task<ConnectionDto> UpdateTagAsync(Guid connectionId, Guid tagId, TagRequest request, CancellationToken cancellationToken = default);
    Task<ConnectionDto> RemoveTagAsync(Guid connectionId, Guid tagId, CancellationToken cancellationToken = default);

    Task<ConnectionDto> AddAlarmRuleAsync(Guid connectionId, AlarmRuleRequest request, CancellationToken cancellationToken = default);
    Task<ConnectionDto> UpdateAlarmRuleAsync(
        Guid connectionId,
        Guid alarmRuleId,
        AlarmRuleRequest request,
        CancellationToken cancellationToken = default);
    Task<ConnectionDto> RemoveAlarmRuleAsync(Guid connectionId, Guid alarmRuleId, CancellationToken cancellationToken = default);

    Task<ConnectionDto> AddHandshakeAsync(Guid connectionId, HandshakeRequest request, CancellationToken cancellationToken = default);
    Task<ConnectionDto> UpdateHandshakeAsync(
        Guid connectionId,
        Guid handshakeId,
        HandshakeRequest request,
        CancellationToken cancellationToken = default);
    Task<ConnectionDto> RemoveHandshakeAsync(Guid connectionId, Guid handshakeId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Configuration of edge gateways and machine connections (tags, alarm rules, handshakes). Every change raises the
/// configuration version of the gateway concerned, which makes the gateway reload its configuration.
/// </summary>
internal sealed class MachineConfigurationService(
    MachineData data,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock,
    IOptions<MachineIntegrationOptions> options) : IMachineConfigurationService
{
    private IApplicationDbContext Db => data.Db;

    public async Task<IReadOnlyList<ProtocolDto>> ProtocolsAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Read, cancellationToken);
        var protocols = new List<ProtocolDto>();
        foreach (var descriptor in ProtocolCatalog.All)
        {
            var isAllowed = descriptor.IsImplemented
                && (!descriptor.IsSimulation || options.Value.AllowSimulatedMachines);
            protocols.Add(new ProtocolDto(
                descriptor.Protocol,
                descriptor.Name,
                descriptor.IsImplemented,
                descriptor.IsSimulation,
                isAllowed,
                descriptor.EndpointHelp,
                descriptor.AddressHelp));
        }
        return protocols;
    }

    public async Task<IReadOnlyList<MachineOptionDto>> MachinesAsync(
        Guid? plantId,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Read, cancellationToken);
        var places = await data.MachinePlacesAsync(null, cancellationToken);
        var machines = new List<MachineOptionDto>();
        foreach (var place in places.Values.OrderBy(machinePlace => machinePlace.Code))
        {
            if (!place.IsActive)
            {
                continue;
            }
            if (plantId is not null && place.PlantId != plantId)
            {
                continue;
            }
            machines.Add(new MachineOptionDto(
                place.MachineId,
                place.Code,
                place.Name,
                place.WorkCenterId,
                place.WorkCenterCode,
                place.PlantId));
        }
        return machines;
    }

    // ---- gateways ------------------------------------------------------------------------------

    public async Task<IReadOnlyList<GatewayDto>> GatewaysAsync(Guid? plantId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Read, cancellationToken);
        var query = Db.EdgeGateways.AsNoTracking();
        if (plantId is not null)
        {
            query = query.Where(edgeGateway => edgeGateway.PlantId == plantId);
        }
        var gateways = await query.OrderBy(edgeGateway => edgeGateway.Code).ToListAsync(cancellationToken);
        return await ToGatewayDtosAsync(gateways, cancellationToken);
    }

    public async Task<GatewayDto> GetGatewayAsync(Guid gatewayId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Read, cancellationToken);
        var gateway = await LoadGatewayAsync(gatewayId, tracking: false, cancellationToken);
        var gatewayDtos = await ToGatewayDtosAsync([gateway], cancellationToken);
        return gatewayDtos[0];
    }

    public async Task<GatewayDto> CreateGatewayAsync(GatewayRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Configure, cancellationToken);
        var plantExists = await Db.Plants.AnyAsync(plant => plant.Id == request.PlantId, cancellationToken);
        if (!plantExists)
        {
            throw new ValidationFailedException("plantId", "The plant does not exist.");
        }
        var gateway = new EdgeGateway(request.PlantId, request.Code, request.Name, request.Description);
        gateway.SetIntegratorMode(request.IntegratorMode);
        Db.EdgeGateways.Add(gateway);
        Db.EdgeGatewayStatuses.Add(new EdgeGatewayStatus(gateway.Id));
        await Db.SaveChangesAsync(cancellationToken);
        return await GetGatewayAsync(gateway.Id, cancellationToken);
    }

    public async Task<GatewayDto> UpdateGatewayAsync(
        Guid gatewayId,
        GatewayRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Configure, cancellationToken);
        var gateway = await LoadGatewayAsync(gatewayId, tracking: true, cancellationToken);
        if (request.Version is { } expectedVersion)
        {
            Db.ExpectVersion(gateway, expectedVersion);
        }
        gateway.Update(request.Name, request.Description);
        gateway.SetIntegratorMode(request.IntegratorMode);
        await Db.SaveChangesAsync(cancellationToken);
        return await GetGatewayAsync(gatewayId, cancellationToken);
    }

    public async Task<GatewayDto> SetGatewayEnabledAsync(
        Guid gatewayId,
        bool enabled,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Configure, cancellationToken);
        var gateway = await LoadGatewayAsync(gatewayId, tracking: true, cancellationToken);
        if (enabled)
        {
            gateway.Enable();
        }
        else
        {
            gateway.Disable();
        }
        await Db.SaveChangesAsync(cancellationToken);
        return await GetGatewayAsync(gatewayId, cancellationToken);
    }

    public async Task<GatewayKeyDto> IssueGatewayKeyAsync(Guid gatewayId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Configure, cancellationToken);
        var gateway = await LoadGatewayAsync(gatewayId, tracking: true, cancellationToken);
        var key = GatewayKeys.Generate(gateway.Id);
        gateway.IssueKey(GatewayKeys.Hash(key), clock.UtcNow);
        audit.Record(
            AuditAction.Updated,
            nameof(EdgeGateway),
            gateway.Id.ToString(),
            $"New key issued for edge gateway {gateway.Code}; the previous key no longer works.");
        await Db.SaveChangesAsync(cancellationToken);
        var instructions =
            "Store this key on the gateway computer, for example in the environment variable EdgeGateway__GatewayKey. " +
            "It is shown only once. Issue a new key if it is lost or exposed.";
        return new GatewayKeyDto(gateway.Id, gateway.Code, key, instructions);
    }

    // ---- connections ---------------------------------------------------------------------------

    public async Task<IReadOnlyList<ConnectionSummaryDto>> ConnectionsAsync(
        Guid? gatewayId,
        Guid? machineId,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Read, cancellationToken);
        var query = Db.MachineConnections.AsNoTracking().Include(machineConnection => machineConnection.Tags).AsQueryable();
        if (gatewayId is not null)
        {
            query = query.Where(machineConnection => machineConnection.EdgeGatewayId == gatewayId);
        }
        if (machineId is not null)
        {
            query = query.Where(machineConnection => machineConnection.MachineId == machineId);
        }
        var connections = await query.OrderBy(machineConnection => machineConnection.Code).ToListAsync(cancellationToken);
        return await ToSummariesAsync(connections, cancellationToken);
    }

    public async Task<ConnectionDto> GetConnectionAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Read, cancellationToken);
        var connection = await LoadConnectionAsync(connectionId, tracking: false, cancellationToken);
        return await ToConnectionDtoAsync(connection, cancellationToken);
    }

    public async Task<ConnectionDto> CreateConnectionAsync(
        ConnectionRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Configure, cancellationToken);
        EnsureProtocolAllowed(request.Protocol);
        var gateway = await LoadGatewayAsync(request.EdgeGatewayId, tracking: true, cancellationToken);
        await EnsureMachineInGatewayPlantAsync(request.MachineId, gateway, cancellationToken);

        var connection = new MachineConnection(request.MachineId, gateway.Id, request.Code, ToSettings(request));
        Db.MachineConnections.Add(connection);
        Db.ConnectionStatuses.Add(new ConnectionStatus(connection.Id, connection.MachineId));
        var machineHasStatus = await Db.MachineStatuses.AnyAsync(
            machineStatus => machineStatus.Id == request.MachineId,
            cancellationToken);
        if (!machineHasStatus)
        {
            Db.MachineStatuses.Add(new MachineStatus(request.MachineId));
        }
        gateway.ConfigurationChanged();
        await Db.SaveChangesAsync(cancellationToken);
        return await GetConnectionAsync(connection.Id, cancellationToken);
    }

    public async Task<ConnectionDto> UpdateConnectionAsync(
        Guid connectionId,
        ConnectionRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Configure, cancellationToken);
        var connection = await LoadConnectionAsync(connectionId, tracking: true, cancellationToken);
        if (request.Version is { } expectedVersion)
        {
            Db.ExpectVersion(connection, expectedVersion);
        }
        if (request.MachineId != connection.MachineId || request.EdgeGatewayId != connection.EdgeGatewayId)
        {
            throw new DomainException(
                "The machine and gateway of a connection cannot change. Create a new connection instead.");
        }
        if (request.Protocol != connection.Protocol)
        {
            EnsureProtocolAllowed(request.Protocol);
        }
        connection.Update(ToSettings(request));
        await MarkGatewayChangedAsync(connection.EdgeGatewayId, cancellationToken);
        await Db.SaveChangesAsync(cancellationToken);
        return await GetConnectionAsync(connectionId, cancellationToken);
    }

    public async Task<ConnectionDto> SetConnectionEnabledAsync(
        Guid connectionId,
        bool enabled,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Configure, cancellationToken);
        var connection = await LoadConnectionAsync(connectionId, tracking: true, cancellationToken);
        if (enabled)
        {
            EnsureProtocolAllowed(connection.Protocol);
            connection.Enable();
        }
        else
        {
            connection.Disable();
        }
        await MarkGatewayChangedAsync(connection.EdgeGatewayId, cancellationToken);
        await Db.SaveChangesAsync(cancellationToken);
        return await GetConnectionAsync(connectionId, cancellationToken);
    }

    public async Task DeleteConnectionAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Configure, cancellationToken);
        var connection = await LoadConnectionAsync(connectionId, tracking: true, cancellationToken);
        foreach (var tag in connection.Tags)
        {
            await EnsureTagNotInActionGroupAsync(tag.Id, cancellationToken);
        }
        connection.Disable();
        Db.MachineConnections.Remove(connection);
        await MarkGatewayChangedAsync(connection.EdgeGatewayId, cancellationToken);
        await Db.SaveChangesAsync(cancellationToken);
    }

    // ---- tags, alarm rules, handshakes ---------------------------------------------------------

    public Task<ConnectionDto> AddTagAsync(Guid connectionId, TagRequest request, CancellationToken cancellationToken = default)
    {
        return ChangeConnectionAsync(
            connectionId,
            connection => connection.AddTag(ToTagSettings(request)),
            cancellationToken);
    }

    public Task<ConnectionDto> UpdateTagAsync(
        Guid connectionId,
        Guid tagId,
        TagRequest request,
        CancellationToken cancellationToken = default)
    {
        return ChangeConnectionAsync(
            connectionId,
            connection => connection.UpdateTag(tagId, ToTagSettings(request)),
            cancellationToken);
    }

    public async Task<ConnectionDto> RemoveTagAsync(Guid connectionId, Guid tagId, CancellationToken cancellationToken = default)
    {
        await EnsureTagNotInActionGroupAsync(tagId, cancellationToken);
        return await ChangeConnectionAsync(connectionId, connection => connection.RemoveTag(tagId), cancellationToken);
    }

    /// <summary>A point that belongs to an action group cannot be removed; the group would lose its data.</summary>
    private async Task EnsureTagNotInActionGroupAsync(Guid tagId, CancellationToken cancellationToken)
    {
        var groupCode = await Db.ActionGroups
            .Where(actionGroup => actionGroup.Points.Any(point => point.TagId == tagId))
            .Select(actionGroup => actionGroup.Code)
            .FirstOrDefaultAsync(cancellationToken);
        if (groupCode is not null)
        {
            throw new DomainException(
                $"The point is used by action group {groupCode}. Remove it from the group first.");
        }
    }

    public Task<ConnectionDto> AddAlarmRuleAsync(
        Guid connectionId,
        AlarmRuleRequest request,
        CancellationToken cancellationToken = default)
    {
        return ChangeConnectionAsync(
            connectionId,
            connection => connection.AddAlarmRule(ToAlarmSettings(request)),
            cancellationToken);
    }

    public Task<ConnectionDto> UpdateAlarmRuleAsync(
        Guid connectionId,
        Guid alarmRuleId,
        AlarmRuleRequest request,
        CancellationToken cancellationToken = default)
    {
        return ChangeConnectionAsync(
            connectionId,
            connection => connection.UpdateAlarmRule(alarmRuleId, ToAlarmSettings(request)),
            cancellationToken);
    }

    public Task<ConnectionDto> RemoveAlarmRuleAsync(
        Guid connectionId,
        Guid alarmRuleId,
        CancellationToken cancellationToken = default)
    {
        return ChangeConnectionAsync(
            connectionId,
            connection => connection.RemoveAlarmRule(alarmRuleId),
            cancellationToken);
    }

    public Task<ConnectionDto> AddHandshakeAsync(
        Guid connectionId,
        HandshakeRequest request,
        CancellationToken cancellationToken = default)
    {
        return ChangeConnectionAsync(
            connectionId,
            connection => connection.AddHandshake(ToHandshakeSettings(request)),
            cancellationToken);
    }

    public Task<ConnectionDto> UpdateHandshakeAsync(
        Guid connectionId,
        Guid handshakeId,
        HandshakeRequest request,
        CancellationToken cancellationToken = default)
    {
        return ChangeConnectionAsync(
            connectionId,
            connection => connection.UpdateHandshake(handshakeId, ToHandshakeSettings(request)),
            cancellationToken);
    }

    public Task<ConnectionDto> RemoveHandshakeAsync(
        Guid connectionId,
        Guid handshakeId,
        CancellationToken cancellationToken = default)
    {
        return ChangeConnectionAsync(
            connectionId,
            connection => connection.RemoveHandshake(handshakeId),
            cancellationToken);
    }

    // ---- helpers -------------------------------------------------------------------------------

    private async Task<ConnectionDto> ChangeConnectionAsync(
        Guid connectionId,
        Action<MachineConnection> change,
        CancellationToken cancellationToken)
    {
        await guard.DemandAsync(Permissions.Machines.Configure, cancellationToken);
        var connection = await LoadConnectionAsync(connectionId, tracking: true, cancellationToken);
        change(connection);
        await MarkGatewayChangedAsync(connection.EdgeGatewayId, cancellationToken);
        await Db.SaveChangesAsync(cancellationToken);
        return await GetConnectionAsync(connectionId, cancellationToken);
    }

    private async Task MarkGatewayChangedAsync(Guid gatewayId, CancellationToken cancellationToken)
    {
        var gateway = await LoadGatewayAsync(gatewayId, tracking: true, cancellationToken);
        gateway.ConfigurationChanged();
    }

    private void EnsureProtocolAllowed(MachineProtocol protocol)
    {
        var descriptor = ProtocolCatalog.Describe(protocol);
        if (descriptor.IsSimulation && !options.Value.AllowSimulatedMachines)
        {
            throw new DomainException(
                "Simulated machines are not allowed in this environment. They can only be used where " +
                "MachineIntegration:AllowSimulatedMachines is switched on (development and test).");
        }
    }

    private async Task EnsureMachineInGatewayPlantAsync(
        Guid machineId,
        EdgeGateway gateway,
        CancellationToken cancellationToken)
    {
        var place = await data.MachinePlaceAsync(machineId, cancellationToken);
        if (place is null)
        {
            throw new ValidationFailedException("machineId", "The machine does not exist.");
        }
        if (!place.IsActive)
        {
            throw new DomainException($"Machine {place.Code} is inactive.");
        }
        if (place.PlantId != gateway.PlantId)
        {
            throw new DomainException(
                $"Machine {place.Code} is in another plant than gateway {gateway.Code}. A gateway serves the machines of its own plant.");
        }
    }

    private async Task<EdgeGateway> LoadGatewayAsync(Guid gatewayId, bool tracking, CancellationToken cancellationToken)
    {
        IQueryable<EdgeGateway> query;
        if (tracking)
        {
            query = Db.EdgeGateways;
        }
        else
        {
            query = Db.EdgeGateways.AsNoTracking();
        }
        var gateway = await query.FirstOrDefaultAsync(edgeGateway => edgeGateway.Id == gatewayId, cancellationToken);
        if (gateway is null)
        {
            throw new NotFoundException("Edge gateway", gatewayId);
        }
        return gateway;
    }

    private async Task<MachineConnection> LoadConnectionAsync(
        Guid connectionId,
        bool tracking,
        CancellationToken cancellationToken)
    {
        var connection = await data
            .ConnectionsWithDetails(tracking)
            .FirstOrDefaultAsync(machineConnection => machineConnection.Id == connectionId, cancellationToken);
        if (connection is null)
        {
            throw new NotFoundException("Machine connection", connectionId);
        }
        return connection;
    }

    private async Task<IReadOnlyList<GatewayDto>> ToGatewayDtosAsync(
        IReadOnlyList<EdgeGateway> gateways,
        CancellationToken cancellationToken)
    {
        var gatewayIds = gateways.Select(edgeGateway => edgeGateway.Id).ToList();
        var statuses = await Db.EdgeGatewayStatuses
            .AsNoTracking()
            .Where(edgeGatewayStatus => gatewayIds.Contains(edgeGatewayStatus.Id))
            .ToDictionaryAsync(edgeGatewayStatus => edgeGatewayStatus.Id, cancellationToken);
        var connectionCounts = await Db.MachineConnections
            .AsNoTracking()
            .Where(machineConnection => gatewayIds.Contains(machineConnection.EdgeGatewayId))
            .GroupBy(machineConnection => machineConnection.EdgeGatewayId)
            .Select(group => new { GatewayId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(entry => entry.GatewayId, entry => entry.Count, cancellationToken);
        var plantCodes = await data.PlantCodesAsync(cancellationToken);
        var now = clock.UtcNow;
        var offlineAfter = TimeSpan.FromSeconds(options.Value.GatewayOfflineAfterSeconds);

        var gatewayDtos = new List<GatewayDto>();
        foreach (var gateway in gateways)
        {
            var status = statuses.GetValueOrDefault(gateway.Id);
            var lastSeen = status?.LastSeenAtUtc;
            var isOnline = lastSeen is not null && now - lastSeen.Value <= offlineAfter;
            gatewayDtos.Add(new GatewayDto(
                gateway.Id,
                gateway.Code,
                gateway.Name,
                gateway.Description,
                gateway.PlantId,
                plantCodes.GetValueOrDefault(gateway.PlantId, "?"),
                gateway.IsEnabled,
                gateway.KeyHash is not null,
                gateway.KeyIssuedAtUtc,
                gateway.ConfigurationVersion,
                status?.ReportedConfigurationVersion,
                lastSeen,
                isOnline,
                status?.AgentVersion,
                status?.HostName,
                status?.BufferedSampleCount ?? 0,
                status?.DroppedSampleCount ?? 0,
                status?.OldestBufferedSampleUtc,
                connectionCounts.GetValueOrDefault(gateway.Id),
                gateway.Version,
                gateway.IntegratorMode));
        }
        return gatewayDtos;
    }

    internal async Task<IReadOnlyList<ConnectionSummaryDto>> ToSummariesAsync(
        IReadOnlyList<MachineConnection> connections,
        CancellationToken cancellationToken)
    {
        return await ConnectionSummaries.BuildAsync(data, connections, cancellationToken);
    }

    private async Task<ConnectionDto> ToConnectionDtoAsync(MachineConnection connection, CancellationToken cancellationToken)
    {
        var summaries = await ToSummariesAsync([connection], cancellationToken);
        var tagIds = connection.Tags.Select(machineTag => machineTag.Id).ToList();
        var snapshots = await Db.TagSnapshots
            .AsNoTracking()
            .Where(tagSnapshot => tagIds.Contains(tagSnapshot.Id))
            .ToDictionaryAsync(tagSnapshot => tagSnapshot.Id, cancellationToken);
        var tagCodes = connection.Tags.ToDictionary(machineTag => machineTag.Id, machineTag => machineTag.Code);

        var tags = new List<TagDto>();
        foreach (var tag in connection.Tags.OrderBy(machineTag => machineTag.Code))
        {
            var snapshot = snapshots.GetValueOrDefault(tag.Id);
            tags.Add(new TagDto(
                tag.Id,
                tag.Code,
                tag.Name,
                tag.Address,
                tag.DataType,
                tag.Access,
                tag.Role,
                tag.ScaleFactor,
                tag.Offset,
                tag.Deadband,
                tag.EngineeringUnit,
                tag.IsHistorized,
                tag.IsEnabled,
                snapshot?.Value,
                snapshot?.Quality,
                snapshot?.SourceTimestampUtc,
                tag.PointGroup));
        }

        var alarmRules = new List<AlarmRuleDto>();
        foreach (var alarmRule in connection.AlarmRules.OrderBy(rule => rule.Code))
        {
            alarmRules.Add(new AlarmRuleDto(
                alarmRule.Id,
                alarmRule.Code,
                alarmRule.TagId,
                tagCodes.GetValueOrDefault(alarmRule.TagId, "?"),
                alarmRule.Condition,
                alarmRule.Threshold,
                alarmRule.Severity,
                alarmRule.Message,
                alarmRule.RaiseAndon,
                alarmRule.AndonCategory,
                alarmRule.IsEnabled));
        }

        var handshakes = new List<HandshakeDto>();
        foreach (var handshake in connection.Handshakes.OrderBy(handshakeRule => handshakeRule.Code))
        {
            handshakes.Add(new HandshakeDto(
                handshake.Id,
                handshake.Code,
                handshake.TriggerTagId,
                tagCodes.GetValueOrDefault(handshake.TriggerTagId, "?"),
                handshake.TriggerValue,
                handshake.Action,
                handshake.AcknowledgeTagId,
                tagCodes.GetValueOrDefault(handshake.AcknowledgeTagId, "?"),
                handshake.SuccessValue,
                handshake.FailureValue,
                handshake.IsEnabled));
        }

        return new ConnectionDto(
            summaries[0],
            connection.OptionsJson,
            connection.PollingIntervalMilliseconds,
            connection.TimeoutMilliseconds,
            connection.ReconnectMinimumSeconds,
            connection.ReconnectMaximumSeconds,
            tags,
            alarmRules,
            handshakes,
            connection.Version);
    }

    private static ConnectionSettings ToSettings(ConnectionRequest request)
    {
        return new ConnectionSettings(
            request.Name,
            request.Protocol,
            request.Endpoint,
            request.Port,
            request.OptionsJson,
            request.PollingIntervalMilliseconds,
            request.TimeoutMilliseconds,
            request.ReconnectMinimumSeconds,
            request.ReconnectMaximumSeconds,
            request.AutoReportProduction);
    }

    private static TagSettings ToTagSettings(TagRequest request)
    {
        return new TagSettings(
            request.Code,
            request.Name,
            request.Address,
            request.DataType,
            request.Access,
            request.Role,
            request.ScaleFactor,
            request.Offset,
            request.Deadband,
            request.EngineeringUnit,
            request.IsHistorized,
            request.IsEnabled,
            request.PointGroup);
    }

    private static AlarmRuleSettings ToAlarmSettings(AlarmRuleRequest request)
    {
        return new AlarmRuleSettings(
            request.Code,
            request.TagId,
            request.Condition,
            request.Threshold,
            request.Severity,
            request.Message,
            request.RaiseAndon,
            request.AndonCategory,
            request.IsEnabled);
    }

    private static HandshakeSettings ToHandshakeSettings(HandshakeRequest request)
    {
        return new HandshakeSettings(
            request.Code,
            request.TriggerTagId,
            request.TriggerValue,
            request.Action,
            request.AcknowledgeTagId,
            request.SuccessValue,
            request.FailureValue,
            request.IsEnabled);
    }
}

/// <summary>Builds connection summaries (shared by configuration and monitoring).</summary>
internal static class ConnectionSummaries
{
    public static async Task<IReadOnlyList<ConnectionSummaryDto>> BuildAsync(
        MachineData data,
        IReadOnlyList<MachineConnection> connections,
        CancellationToken cancellationToken)
    {
        var connectionIds = connections.Select(machineConnection => machineConnection.Id).ToList();
        var machineIds = connections.Select(machineConnection => machineConnection.MachineId).Distinct().ToList();
        var gatewayIds = connections.Select(machineConnection => machineConnection.EdgeGatewayId).Distinct().ToList();
        var statuses = await data.Db.ConnectionStatuses
            .AsNoTracking()
            .Where(connectionStatus => connectionIds.Contains(connectionStatus.Id))
            .ToDictionaryAsync(connectionStatus => connectionStatus.Id, cancellationToken);
        var machines = await data.Db.Machines
            .AsNoTracking()
            .Where(machine => machineIds.Contains(machine.Id))
            .ToDictionaryAsync(machine => machine.Id, machine => (machine.Code, machine.Name), cancellationToken);
        var gatewayCodes = await data.Db.EdgeGateways
            .AsNoTracking()
            .Where(edgeGateway => gatewayIds.Contains(edgeGateway.Id))
            .ToDictionaryAsync(edgeGateway => edgeGateway.Id, edgeGateway => edgeGateway.Code, cancellationToken);

        var summaries = new List<ConnectionSummaryDto>();
        foreach (var connection in connections)
        {
            var status = statuses.GetValueOrDefault(connection.Id);
            (string Code, string Name) machine = machines.GetValueOrDefault(connection.MachineId, ("?", "?"));
            var state = status?.State ?? ConnectionState.Unknown;
            if (!connection.IsEnabled)
            {
                state = ConnectionState.Disabled;
            }
            summaries.Add(new ConnectionSummaryDto(
                connection.Id,
                connection.Code,
                connection.Name,
                connection.MachineId,
                machine.Code,
                machine.Name,
                connection.EdgeGatewayId,
                gatewayCodes.GetValueOrDefault(connection.EdgeGatewayId, "?"),
                connection.Protocol,
                connection.Endpoint,
                connection.Port,
                connection.IsEnabled,
                connection.AutoReportProduction,
                state,
                status?.StateSinceUtc,
                status?.LastDataAtUtc,
                status?.LastError,
                status?.ReconnectCount ?? 0,
                connection.Tags.Count));
        }
        return summaries;
    }
}
