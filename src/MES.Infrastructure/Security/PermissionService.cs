using System.Text.Json;
using MES.Application.Abstractions;
using MES.Domain.Audit;
using MES.Infrastructure.Persistence;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace MES.Infrastructure.Security;

/// <summary>
/// Effective permissions = union of permission claims on the user's roles. Inactive users have none.
/// Cached for a short time and invalidated whenever roles or role permissions change, so revocations
/// take effect without the user signing out.
/// </summary>
internal sealed class PermissionService(MesDbContext db, IMemoryCache cache) : IPermissionService
{
    private static readonly TimeSpan Ttl = TimeSpan.FromSeconds(60);
    private static CancellationTokenSource _resetAll = new();

    public async Task<IReadOnlySet<string>> GetPermissionsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (cache.TryGetValue(Key(userId), out IReadOnlySet<string>? cached) && cached is not null) return cached;

        var active = await db.Users.AsNoTracking().Where(u => u.Id == userId).Select(u => u.IsActive).FirstOrDefaultAsync(cancellationToken);
        IReadOnlySet<string> result = !active
            ? new HashSet<string>()
            : (await (from ur in db.UserRoles.AsNoTracking()
                      join rc in db.RoleClaims.AsNoTracking() on ur.RoleId equals rc.RoleId
                      where ur.UserId == userId && rc.ClaimType == Permissions.ClaimType
                      select rc.ClaimValue!).Distinct().ToListAsync(cancellationToken)).ToHashSet();

        cache.Set(Key(userId), result, new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = Ttl }
            .AddExpirationToken(new Microsoft.Extensions.Primitives.CancellationChangeToken(_resetAll.Token)));
        return result;
    }

    public void Invalidate(Guid userId) => cache.Remove(Key(userId));

    public void InvalidateAll()
    {
        var old = Interlocked.Exchange(ref _resetAll, new CancellationTokenSource());
        old.Cancel();
        old.Dispose();
    }

    private static string Key(Guid userId) => $"mes:perm:{userId}";
}

internal sealed class AuditTrail(MesDbContext db, ICurrentUser user, ITenantContext tenant, IClock clock, ICorrelationIdAccessor? correlation = null) : IAuditTrail
{
    public void Record(AuditAction action, string entityType, string entityId, string description, object? details = null)
    {
        db.AuditEntries.Add(new AuditEntry(tenant.TenantId, user.UserId?.ToString(), user.UserName ?? "system", action, entityType, entityId,
            details is null ? null : JsonSerializer.Serialize(details), description, correlation?.CorrelationId, clock.UtcNow));
    }
}
