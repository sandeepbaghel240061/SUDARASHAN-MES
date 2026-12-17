using System.Security.Claims;
using MES.Application.Abstractions;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Infrastructure.Security;

/// <summary>Runs the current service scope as a non-user actor (background job or gateway) of one tenant.</summary>
internal sealed class BackgroundTenantScope(IPrincipalAccessor principalAccessor, IApplicationDbContext dbContext)
    : IBackgroundTenantScope
{
    public async Task<IReadOnlyList<Guid>> ActiveTenantIdsAsync(CancellationToken cancellationToken = default)
    {
        var tenantIds = await dbContext.Tenants
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(tenant => tenant.IsActive && !tenant.IsDeleted)
            .Select(tenant => tenant.Id)
            .ToListAsync(cancellationToken);
        return tenantIds;
    }

    public void Enter(Guid tenantId, string actorName)
    {
        // No user id claim: the actor is not a user, so it never passes a permission check.
        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.Name, actorName),
            new Claim(MesClaimTypes.TenantId, tenantId.ToString()),
        ], "background", ClaimTypes.Name, ClaimTypes.Role);
        principalAccessor.Principal = new ClaimsPrincipal(identity);
    }
}
