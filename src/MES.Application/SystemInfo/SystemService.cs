using MES.Application.Abstractions;
using MES.Domain.MasterData;
using MES.Shared.Modules;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Application.SystemInfo;

public sealed record DashboardSummary(
    int Companies, int Plants, int ProductionLines, int WorkCenters, int Machines, int Warehouses,
    int Materials, int ActiveMaterials, int Products, int RevisionsInReview, int Operators, int ToolsCalibrationOverdue,
    int ActiveSessions, int FailedLoginsLast24h, int AuditEventsLast24h);

public interface ISystemService
{
    Task<DashboardSummary> GetDashboardAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ModuleInfo>> GetModulesAsync(CancellationToken cancellationToken = default);
}

internal sealed class SystemService(
    IApplicationDbContext dbContext,
    IAccessGuard guard,
    ICurrentUser user,
    IClock clock) : ISystemService
{
    public async Task<DashboardSummary> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Organization.Read, cancellationToken);
        var now = clock.UtcNow;
        var since = now.AddDays(-1);
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var tenant = user.TenantId;
        // Sequential awaits: a DbContext does not support concurrent queries.
        return new DashboardSummary(
            await dbContext.Companies.CountAsync(cancellationToken),
            await dbContext.Plants.CountAsync(cancellationToken),
            await dbContext.ProductionLines.CountAsync(cancellationToken),
            await dbContext.WorkCenters.CountAsync(cancellationToken),
            await dbContext.Machines.CountAsync(cancellationToken),
            await dbContext.Warehouses.CountAsync(cancellationToken),
            await dbContext.Materials.CountAsync(cancellationToken),
            await dbContext.Materials.CountAsync(
                material => material.Status == MaterialStatus.Active,
                cancellationToken),
            await dbContext.Products.CountAsync(cancellationToken),
            await dbContext.Products
                .SelectMany(product => product.Revisions)
                .CountAsync(productRevision => productRevision.Status == RevisionStatus.InReview, cancellationToken),
            await dbContext.Operators.CountAsync(@operator => @operator.IsActive, cancellationToken),
            await dbContext.Tools.CountAsync(
                tool => tool.CalibrationDueOn != null
                    && tool.CalibrationDueOn < today
                    && tool.Status != ToolStatus.Retired,
                cancellationToken),
            await dbContext.UserSessions.CountAsync(
                userSession => userSession.TenantId == tenant
                    && userSession.RevokedAtUtc == null
                    && userSession.ExpiresAtUtc > now,
                cancellationToken),
            await dbContext.LoginAttempts.CountAsync(
                loginAttempt => loginAttempt.TenantId == tenant
                    && loginAttempt.Result != Domain.Security.LoginResult.Succeeded
                    && loginAttempt.OccurredAtUtc >= since,
                cancellationToken),
            await dbContext.AuditEntries.CountAsync(
                auditEntry => auditEntry.TenantId == tenant && auditEntry.OccurredAtUtc >= since,
                cancellationToken));
    }

    public async Task<IReadOnlyList<ModuleInfo>> GetModulesAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.System.Read, cancellationToken);
        return ModuleCatalog.Modules;
    }
}
