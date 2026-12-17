using MES.Application.Abstractions;
using MES.MachineIntegration.Services;
using MES.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace MES.API.Infrastructure;

/// <summary>
/// Live updates for screens and dashboards: connect to /hubs/shopfloor with the access token
/// (query string access_token) and listen for MachineChanged, AlarmChanged and AndonChanged. Each message carries
/// only ids; load the details through the REST API. Clients only receive messages of their own tenant.
/// </summary>
[Authorize]
public sealed class ShopFloorHub : Hub
{
    public static string TenantGroup(Guid tenantId)
    {
        return "tenant:" + tenantId.ToString("N");
    }

    public override async Task OnConnectedAsync()
    {
        var tenantClaim = Context.User?.FindFirst(MesClaimTypes.TenantId)?.Value;
        if (Guid.TryParse(tenantClaim, out var tenantId))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, TenantGroup(tenantId));
        }
        await base.OnConnectedAsync();
    }
}

internal sealed class SignalRLiveUpdates(IHubContext<ShopFloorHub> hubContext, ICurrentUser currentUser)
    : ILiveUpdatePublisher
{
    public Task MachineChangedAsync(Guid machineId, CancellationToken cancellationToken = default)
    {
        return SendAsync("MachineChanged", new { machineId }, cancellationToken);
    }

    public Task AlarmChangedAsync(Guid machineId, Guid alarmId, CancellationToken cancellationToken = default)
    {
        return SendAsync("AlarmChanged", new { machineId, alarmId }, cancellationToken);
    }

    public Task AndonChangedAsync(Guid andonCallId, CancellationToken cancellationToken = default)
    {
        return SendAsync("AndonChanged", new { andonCallId }, cancellationToken);
    }

    private Task SendAsync(string messageName, object payload, CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is not { } tenantId)
        {
            return Task.CompletedTask;
        }
        return hubContext.Clients.Group(ShopFloorHub.TenantGroup(tenantId)).SendAsync(messageName, payload, cancellationToken);
    }
}
