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
    Task<DashboardSummary> GetDashboardAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ModuleInfo>> GetModulesAsync(CancellationToken ct = default);
}

internal sealed class SystemService(IApplicationDbContext db, IAccessGuard guard, ICurrentUser user, IClock clock) : ISystemService
{
    public async Task<DashboardSummary> GetDashboardAsync(CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Organization.Read, ct);
        var now = clock.UtcNow;
        var since = now.AddDays(-1);
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var tenant = user.TenantId;
        // Sequential awaits: a DbContext does not support concurrent queries.
        return new DashboardSummary(
            await db.Companies.CountAsync(ct),
            await db.Plants.CountAsync(ct),
            await db.ProductionLines.CountAsync(ct),
            await db.WorkCenters.CountAsync(ct),
            await db.Machines.CountAsync(ct),
            await db.Warehouses.CountAsync(ct),
            await db.Materials.CountAsync(ct),
            await db.Materials.CountAsync(m => m.Status == MaterialStatus.Active, ct),
            await db.Products.CountAsync(ct),
            await db.Products.SelectMany(p => p.Revisions).CountAsync(r => r.Status == RevisionStatus.InReview, ct),
            await db.Operators.CountAsync(o => o.IsActive, ct),
            await db.Tools.CountAsync(t => t.CalibrationDueOn != null && t.CalibrationDueOn < today && t.Status != ToolStatus.Retired, ct),
            await db.UserSessions.CountAsync(s => s.TenantId == tenant && s.RevokedAtUtc == null && s.ExpiresAtUtc > now, ct),
            await db.LoginAttempts.CountAsync(l => l.TenantId == tenant && l.Result != Domain.Security.LoginResult.Succeeded && l.OccurredAtUtc >= since, ct),
            await db.AuditEntries.CountAsync(a => a.TenantId == tenant && a.OccurredAtUtc >= since, ct));
    }

    public async Task<IReadOnlyList<ModuleInfo>> GetModulesAsync(CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.System.Read, ct);
        return ModuleCatalog.Modules;
    }
}
