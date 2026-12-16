using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Application.Security;
using MES.Domain.Audit;
using MES.Infrastructure.Identity;
using MES.Infrastructure.Persistence;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace MES.Infrastructure.Security;

/// <summary>
/// User administration within the caller's tenant. Role membership is managed directly (role names
/// are only unique per tenant). Deactivation, password resets and role changes revoke or refresh
/// access immediately and are written to the audit trail.
/// </summary>
internal sealed class UserAdministrationService(
    MesDbContext db,
    UserManager<MesUser> users,
    IAccessGuard guard,
    ICurrentUser currentUser,
    IPermissionService permissions,
    IAuditTrail audit,
    IMemoryCache cache,
    IClock clock) : IUserAdministrationService
{
    private Guid Tenant => currentUser.TenantId ?? throw new UnauthenticatedException();

    public async Task<PagedResult<UserDto>> ListAsync(PageRequest page, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Users.Read, ct);
        var q = db.Users.AsNoTracking().Where(u => u.TenantId == Tenant);
        if (!page.IncludeInactive) q = q.Where(u => u.IsActive);
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var p = QueryExtensions.LikePattern(page.Search);
            q = q.Where(u => EF.Functions.Like(u.NormalizedUserName!, p, "\\") || EF.Functions.Like(u.NormalizedEmail!, p, "\\") || EF.Functions.Like(u.DisplayName.ToUpper(), p, "\\"));
        }
        var total = await q.CountAsync(ct);
        var list = await q.OrderBy(u => u.UserName).Skip(page.Skip).Take(page.SafePageSize).ToListAsync(ct);
        var roles = await RolesByUserAsync(list.Select(u => u.Id).ToList(), ct);
        var now = clock.UtcNow;
        return new PagedResult<UserDto>(list.Select(u => ToDto(u, roles.GetValueOrDefault(u.Id) ?? [], now)).ToList(), total, page.SafePage, page.SafePageSize);
    }

    public async Task<UserDto> GetAsync(Guid id, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Users.Read, ct);
        return await ToDtoAsync(db, await FindAsync(id, ct), clock, ct);
    }

    public async Task<UserDto> CreateAsync(CreateUserRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Users.Manage, ct);
        var roleIds = await ResolveRolesAsync(r.Roles, ct);
        var user = new MesUser
        {
            TenantId = Tenant,
            UserName = (r.UserName ?? "").Trim(),
            Email = (r.Email ?? "").Trim(),
            DisplayName = string.IsNullOrWhiteSpace(r.DisplayName) ? (r.UserName ?? "").Trim() : r.DisplayName.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(r.PhoneNumber) ? null : r.PhoneNumber.Trim(),
            MustChangePassword = r.MustChangePassword,
            PasswordChangedAtUtc = clock.UtcNow,
            LockoutEnabled = true,
        };
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        IdentityErrors.ThrowIfFailed(await users.CreateAsync(user, r.Password ?? ""), "Password");
        foreach (var roleId in roleIds) db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = user.Id, RoleId = roleId });
        audit.Record(AuditAction.SecurityEvent, nameof(MesUser), user.Id.ToString(), $"User {user.UserName} created with roles: {string.Join(", ", r.Roles)}");
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await ToDtoAsync(db, user, clock, ct);
    }

    public async Task<UserDto> UpdateAsync(Guid id, UpdateUserRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Users.Manage, ct);
        var user = await FindAsync(id, ct);
        user.DisplayName = string.IsNullOrWhiteSpace(r.DisplayName) ? user.DisplayName : r.DisplayName.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(r.PhoneNumber) ? null : r.PhoneNumber.Trim();
        IdentityErrors.ThrowIfFailed(await users.SetEmailAsync(user, (r.Email ?? "").Trim()), "Email");
        return await ToDtoAsync(db, user, clock, ct);
    }

    public async Task<UserDto> SetActiveAsync(Guid id, bool active, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Users.Manage, ct);
        var user = await FindAsync(id, ct);
        if (!active && user.Id == currentUser.UserId) throw new ConflictException("You cannot deactivate your own account.");
        if (!active) await EnsureNotLastAdministratorAsync(user.Id, [], ct);
        user.IsActive = active;
        await users.UpdateSecurityStampAsync(user);
        if (!active) await RevokeAllSessionsAsync(user.Id, "User deactivated", ct);
        audit.Record(AuditAction.SecurityEvent, nameof(MesUser), user.Id.ToString(), active ? $"User {user.UserName} activated" : $"User {user.UserName} deactivated");
        await db.SaveChangesAsync(ct);
        permissions.Invalidate(user.Id);
        return await ToDtoAsync(db, user, clock, ct);
    }

    public async Task<UserDto> UnlockAsync(Guid id, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Users.Manage, ct);
        var user = await FindAsync(id, ct);
        await users.SetLockoutEndDateAsync(user, null);
        await users.ResetAccessFailedCountAsync(user);
        audit.Record(AuditAction.SecurityEvent, nameof(MesUser), user.Id.ToString(), $"User {user.UserName} unlocked");
        await db.SaveChangesAsync(ct);
        return await ToDtoAsync(db, user, clock, ct);
    }

    public async Task ResetPasswordAsync(Guid id, ResetPasswordRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Users.Manage, ct);
        var user = await FindAsync(id, ct);
        var token = await users.GeneratePasswordResetTokenAsync(user);
        IdentityErrors.ThrowIfFailed(await users.ResetPasswordAsync(user, token, r.NewPassword ?? ""), "NewPassword");
        user.MustChangePassword = r.MustChangePassword;
        user.PasswordChangedAtUtc = clock.UtcNow;
        await users.UpdateAsync(user);
        await RevokeAllSessionsAsync(user.Id, "Password reset by administrator", ct);
        audit.Record(AuditAction.SecurityEvent, nameof(MesUser), user.Id.ToString(), $"Password of {user.UserName} reset by administrator");
        await db.SaveChangesAsync(ct);
    }

    public async Task<UserDto> SetRolesAsync(Guid id, SetRolesRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Users.Manage, ct);
        var user = await FindAsync(id, ct);
        var roleIds = await ResolveRolesAsync(r.Roles, ct);
        await EnsureNotLastAdministratorAsync(user.Id, roleIds, ct);
        var current = await db.UserRoles.Where(ur => ur.UserId == user.Id).ToListAsync(ct);
        db.UserRoles.RemoveRange(current.Where(c => !roleIds.Contains(c.RoleId)));
        foreach (var roleId in roleIds.Where(rid => current.All(c => c.RoleId != rid)))
            db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = user.Id, RoleId = roleId });
        audit.Record(AuditAction.SecurityEvent, nameof(MesUser), user.Id.ToString(), $"Roles of {user.UserName} set to: {string.Join(", ", r.Roles)}");
        await db.SaveChangesAsync(ct);
        permissions.Invalidate(user.Id);
        return await ToDtoAsync(db, user, clock, ct);
    }

    public async Task ResetMfaAsync(Guid id, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Users.Manage, ct);
        var user = await FindAsync(id, ct);
        await users.SetTwoFactorEnabledAsync(user, false);
        await users.ResetAuthenticatorKeyAsync(user);
        audit.Record(AuditAction.SecurityEvent, nameof(MesUser), user.Id.ToString(), $"MFA of {user.UserName} reset by administrator");
        await db.SaveChangesAsync(ct);
    }

    public async Task<PagedResult<LoginAttemptDto>> GetLoginHistoryAsync(Guid? userId, PageRequest page, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Users.Read, ct);
        var q = db.LoginAttempts.AsNoTracking().Where(l => l.TenantId == Tenant);
        if (userId is { } uid) q = q.Where(l => l.UserId == uid);
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var p = QueryExtensions.LikePattern(page.Search);
            q = q.Where(l => EF.Functions.Like(l.UserName.ToUpper(), p, "\\"));
        }
        return await q.OrderByDescending(l => l.OccurredAtUtc)
            .Select(l => new LoginAttemptDto(l.Id, l.UserId, l.UserName, l.Result, l.Client, l.IpAddress, l.UserAgent, l.OccurredAtUtc))
            .ToPagedAsync(page, ct);
    }

    public async Task<PagedResult<SessionDto>> GetSessionsAsync(Guid? userId, bool activeOnly, PageRequest page, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Users.ManageSessions, ct);
        var now = clock.UtcNow;
        var q = from s in db.UserSessions.AsNoTracking()
                join u in db.Users.AsNoTracking() on s.UserId equals u.Id
                where s.TenantId == Tenant
                select new { s, u.UserName };
        if (userId is { } uid) q = q.Where(x => x.s.UserId == uid);
        if (activeOnly) q = q.Where(x => x.s.RevokedAtUtc == null && x.s.ExpiresAtUtc > now);
        return await q.OrderByDescending(x => x.s.LastSeenAtUtc)
            .Select(x => new SessionDto(x.s.Id, x.s.UserId, x.UserName!, x.s.Client, x.s.IpAddress, x.s.UserAgent, x.s.CreatedAtUtc, x.s.LastSeenAtUtc,
                x.s.ExpiresAtUtc, x.s.RevokedAtUtc, x.s.RevokedBy, x.s.RevokedAtUtc == null && x.s.ExpiresAtUtc > now))
            .ToPagedAsync(page, ct);
    }

    public async Task RevokeSessionAsync(Guid sessionId, string reason, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Users.ManageSessions, ct);
        var session = await db.UserSessions.FirstOrDefaultAsync(s => s.Id == sessionId && s.TenantId == Tenant, ct) ?? throw new NotFoundException("Session", sessionId);
        session.Revoke(guard.ActorName, string.IsNullOrWhiteSpace(reason) ? "Revoked by administrator" : reason, clock.UtcNow);
        audit.Record(AuditAction.SecurityEvent, "UserSession", session.Id.ToString(), $"Session revoked: {reason}");
        await db.SaveChangesAsync(ct);
        cache.Remove(AuthenticationService.SessionKey(sessionId));
    }

    // ---- helpers ----------------------------------------------------------------------------------

    private async Task<MesUser> FindAsync(Guid id, CancellationToken ct)
        => await db.Users.FirstOrDefaultAsync(u => u.Id == id && u.TenantId == Tenant, ct) ?? throw new NotFoundException("User", id);

    private async Task<List<Guid>> ResolveRolesAsync(IReadOnlyList<string>? names, CancellationToken ct)
    {
        var wanted = (names ?? []).Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => n.Trim().ToUpperInvariant()).Distinct().ToList();
        var roles = await db.Roles.Where(r => r.TenantId == Tenant && wanted.Contains(r.NormalizedName!)).Select(r => new { r.Id, r.NormalizedName }).ToListAsync(ct);
        var unknown = wanted.Except(roles.Select(r => r.NormalizedName!)).ToList();
        if (unknown.Count > 0) throw new ValidationFailedException("Roles", $"Unknown roles: {string.Join(", ", unknown)}.");
        return roles.Select(r => r.Id).ToList();
    }

    /// <summary>A tenant must always keep at least one active System Administrator.</summary>
    private async Task EnsureNotLastAdministratorAsync(Guid userId, IReadOnlyCollection<Guid> newRoleIds, CancellationToken ct)
    {
        var adminRoleId = await db.Roles.Where(r => r.TenantId == Tenant && r.NormalizedName == SystemRoles.Administrator.ToUpperInvariant()).Select(r => (Guid?)r.Id).FirstOrDefaultAsync(ct);
        if (adminRoleId is null || newRoleIds.Contains(adminRoleId.Value)) return;
        var isAdmin = await db.UserRoles.AnyAsync(ur => ur.UserId == userId && ur.RoleId == adminRoleId, ct);
        if (!isAdmin) return;
        var otherAdmins = await (from ur in db.UserRoles
                                 join u in db.Users on ur.UserId equals u.Id
                                 where ur.RoleId == adminRoleId && u.Id != userId && u.IsActive
                                 select u.Id).AnyAsync(ct);
        if (!otherAdmins) throw new ConflictException("This is the last active System Administrator. Assign the role to someone else first.");
    }

    private async Task RevokeAllSessionsAsync(Guid userId, string reason, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var sessions = await db.UserSessions.Where(s => s.UserId == userId && s.RevokedAtUtc == null).ToListAsync(ct);
        foreach (var s in sessions)
        {
            s.Revoke(currentUser.UserName ?? "system", reason, now);
            cache.Remove(AuthenticationService.SessionKey(s.Id));
        }
    }

    private async Task<Dictionary<Guid, List<string>>> RolesByUserAsync(List<Guid> userIds, CancellationToken ct)
        => (await (from ur in db.UserRoles.AsNoTracking()
                   join r in db.Roles.AsNoTracking() on ur.RoleId equals r.Id
                   where userIds.Contains(ur.UserId)
                   select new { ur.UserId, r.Name }).ToListAsync(ct))
            .GroupBy(x => x.UserId).ToDictionary(g => g.Key, g => g.Select(x => x.Name!).OrderBy(n => n).ToList());

    internal static async Task<UserDto> ToDtoAsync(MesDbContext db, MesUser u, IClock clock, CancellationToken ct)
    {
        var roles = await (from ur in db.UserRoles.AsNoTracking()
                           join r in db.Roles.AsNoTracking() on ur.RoleId equals r.Id
                           where ur.UserId == u.Id
                           orderby r.Name
                           select r.Name!).ToListAsync(ct);
        return ToDto(u, roles, clock.UtcNow);
    }

    private static UserDto ToDto(MesUser u, IReadOnlyList<string> roles, DateTimeOffset now)
        => new(u.Id, u.UserName!, u.Email ?? "", u.DisplayName, u.PhoneNumber, u.IsActive, u.LockoutEnd is { } end && end > now,
            u.TwoFactorEnabled, u.MustChangePassword, u.CreatedAtUtc, u.LastLoginAtUtc, roles);
}
