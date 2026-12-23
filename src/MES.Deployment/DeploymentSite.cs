using MES.Application.Abstractions;
using MES.Domain.Deployment;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MES.Deployment;

/// <summary>Finds (and on first use creates) the environment that stands for this installation.</summary>
internal sealed class DeploymentSite(IApplicationDbContext db, IOptions<DeploymentSettings> settings)
{
    public async Task<DeploymentEnvironment> LocalEnvironmentAsync(CancellationToken cancellationToken)
    {
        var local = await db.DeploymentEnvironments.FirstOrDefaultAsync(environment => environment.IsLocal, cancellationToken);
        if (local is not null)
        {
            return local;
        }
        var anyPrimary = await db.DeploymentEnvironments.AnyAsync(environment => environment.IsPrimary, cancellationToken);
        local = new DeploymentEnvironment(
            settings.Value.SiteCode,
            settings.Value.SiteName,
            EnvironmentKind.Production,
            settings.Value.SiteName,
            null,
            null,
            null,
            isLocal: true,
            isPrimary: !anyPrimary,
            requiresApproval: false);
        db.DeploymentEnvironments.Add(local);
        await db.SaveChangesAsync(cancellationToken);
        return local;
    }

    public async Task<string> SiteCodeAsync(CancellationToken cancellationToken)
    {
        return (await LocalEnvironmentAsync(cancellationToken)).Code;
    }
}

/// <summary>Finds the handler for each kind of item.</summary>
internal sealed class ItemHandlers(IEnumerable<Items.IDeploymentItemHandler> handlers)
{
    private readonly Dictionary<DeploymentItemKind, Items.IDeploymentItemHandler> byKind = handlers.ToDictionary(handler => handler.Kind);

    public Items.IDeploymentItemHandler For(DeploymentItemKind kind)
    {
        return byKind.TryGetValue(kind, out var handler)
            ? handler
            : throw new MES.Domain.Common.DomainException($"This system cannot handle items of kind {kind}.");
    }

    public IEnumerable<Items.IDeploymentItemHandler> All => byKind.Values;
}
