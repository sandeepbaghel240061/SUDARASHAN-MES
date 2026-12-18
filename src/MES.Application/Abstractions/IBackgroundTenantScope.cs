namespace MES.Application.Abstractions;

/// <summary>
/// Lets work that has no signed-in user (background jobs, edge gateways) run inside one tenant. Entering a tenant
/// sets the tenant used by the data filters and the name written to audit stamps (for example "gateway:GW-01").
/// Use one service scope per tenant.
/// </summary>
public interface IBackgroundTenantScope
{
    Task<IReadOnlyList<Guid>> ActiveTenantIdsAsync(CancellationToken cancellationToken = default);

    void Enter(Guid tenantId, string actorName);
}
