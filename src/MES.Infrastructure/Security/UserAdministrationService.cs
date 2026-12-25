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
    MesDbContext dbContext,
    UserManager<MesUser> users,
    IAccessGuard guard,
    ICurrentUser currentUser,
    IPermissionService permissions,
    IAuditTrail audit,
    IMemoryCache cache,
    IClock clock,
    MES.Application.Licensing.ILicenceLimitGate licenceLimitGate) : IUserAdministrationService
{
    private Guid Tenant => currentUser.TenantId ?? throw new UnauthenticatedException();

    public async Task<PagedResult<UserDto>> ListAsync(PageRequest page, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Users.Read, cancellationToken);
        var mesUserQuery = dbContext.Users.AsNoTracking().Where(mesUser => mesUser.TenantId == Tenant);
        if (!page.IncludeInactive)
        {
            mesUserQuery = mesUserQuery.Where(mesUser => mesUser.IsActive);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var searchPattern = QueryExtensions.LikePattern(page.Search);
            mesUserQuery = mesUserQuery.Where(mesUser => EF.Functions.Like(
                mesUser.NormalizedUserName!,
                searchPattern,
                "\\")
                || EF.Functions.Like(mesUser.NormalizedEmail!, searchPattern, "\\")
                || EF.Functions.Like(mesUser.DisplayName.ToUpper(), searchPattern, "\\"));
        }
        var total = await mesUserQuery.CountAsync(cancellationToken);
        var list = await mesUserQuery
            .OrderBy(mesUser => mesUser.UserName)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .ToListAsync(cancellationToken);
        var roles = await RolesByUserAsync(list.Select(mesUser => mesUser.Id).ToList(), cancellationToken);
        var now = clock.UtcNow;
        return new PagedResult<UserDto>(
            list.Select(mesUser => ToDto(mesUser, roles.GetValueOrDefault(mesUser.Id) ?? [], now)).ToList(),
            total,
            page.SafePage,
            page.SafePageSize);
    }

    public async Task<UserDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Users.Read, cancellationToken);
        return await ToDtoAsync(dbContext, await FindAsync(id, cancellationToken), clock, cancellationToken);
    }

    public async Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Users.Manage, cancellationToken);
        await licenceLimitGate.EnsureCanAddAsync(MES.Application.Licensing.LicensedLimit.ActiveUsers, cancellationToken);
        var roleIds = await ResolveRolesAsync(request.Roles, cancellationToken);
        var user = new MesUser
        {
            TenantId = Tenant,
            UserName = (request.UserName ?? "").Trim(),
            Email = (request.Email ?? "").Trim(),
            DisplayName = string.IsNullOrWhiteSpace(request.DisplayName)
                ? (request.UserName ?? "").Trim()
                : request.DisplayName.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim(),
            MustChangePassword = request.MustChangePassword,
            PasswordChangedAtUtc = clock.UtcNow,
            LockoutEnabled = true,
        };
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        IdentityErrors.ThrowIfFailed(await users.CreateAsync(user, request.Password ?? ""), "Password");
        foreach (var roleId in roleIds)
        {
            dbContext.UserRoles.Add(new IdentityUserRole<Guid> { UserId = user.Id, RoleId = roleId });
        }
        audit.Record(
            AuditAction.SecurityEvent,
            nameof(MesUser),
            user.Id.ToString(),
            $"User {user.UserName} created with roles: {string.Join(", ", request.Roles)}");
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await ToDtoAsync(dbContext, user, clock, cancellationToken);
    }

    public async Task<UserDto> UpdateAsync(
        Guid id,
        UpdateUserRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Users.Manage, cancellationToken);
        var user = await FindAsync(id, cancellationToken);
        user.DisplayName = string.IsNullOrWhiteSpace(request.DisplayName)
            ? user.DisplayName
            : request.DisplayName.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();
        IdentityErrors.ThrowIfFailed(await users.SetEmailAsync(user, (request.Email ?? "").Trim()), "Email");
        return await ToDtoAsync(dbContext, user, clock, cancellationToken);
    }

    public async Task<UserDto> SetActiveAsync(Guid id, bool active, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Users.Manage, cancellationToken);
        var user = await FindAsync(id, cancellationToken);
        if (!active && user.Id == currentUser.UserId)
        {
            throw new ConflictException("You cannot deactivate your own account.");
        }
        if (active && !user.IsActive)
        {
            await licenceLimitGate.EnsureCanAddAsync(MES.Application.Licensing.LicensedLimit.ActiveUsers, cancellationToken);
        }
        if (!active)
        {
            await EnsureNotLastAdministratorAsync(user.Id, [], cancellationToken);
        }
        user.IsActive = active;
        await users.UpdateSecurityStampAsync(user);
        if (!active)
        {
            await RevokeAllSessionsAsync(user.Id, "User deactivated", cancellationToken);
        }
        audit.Record(
            AuditAction.SecurityEvent,
            nameof(MesUser),
            user.Id.ToString(),
            active ? $"User {user.UserName} activated" : $"User {user.UserName} deactivated");
        await dbContext.SaveChangesAsync(cancellationToken);
        permissions.Invalidate(user.Id);
        return await ToDtoAsync(dbContext, user, clock, cancellationToken);
    }

    public async Task<UserDto> UnlockAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Users.Manage, cancellationToken);
        var user = await FindAsync(id, cancellationToken);
        await users.SetLockoutEndDateAsync(user, null);
        await users.ResetAccessFailedCountAsync(user);
        audit.Record(AuditAction.SecurityEvent, nameof(MesUser), user.Id.ToString(), $"User {user.UserName} unlocked");
        await dbContext.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(dbContext, user, clock, cancellationToken);
    }

    public async Task ResetPasswordAsync(
        Guid id,
        ResetPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Users.Manage, cancellationToken);
        var user = await FindAsync(id, cancellationToken);
        var token = await users.GeneratePasswordResetTokenAsync(user);
        IdentityErrors.ThrowIfFailed(
            await users.ResetPasswordAsync(user, token, request.NewPassword ?? ""),
            "NewPassword");
        user.MustChangePassword = request.MustChangePassword;
        user.PasswordChangedAtUtc = clock.UtcNow;
        await users.UpdateAsync(user);
        await RevokeAllSessionsAsync(user.Id, "Password reset by administrator", cancellationToken);
        audit.Record(
            AuditAction.SecurityEvent,
            nameof(MesUser),
            user.Id.ToString(),
            $"Password of {user.UserName} reset by administrator");
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<UserDto> SetRolesAsync(
        Guid id,
        SetRolesRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Users.Manage, cancellationToken);
        var user = await FindAsync(id, cancellationToken);
        var roleIds = await ResolveRolesAsync(request.Roles, cancellationToken);
        await EnsureNotLastAdministratorAsync(user.Id, roleIds, cancellationToken);
        var current = await dbContext.UserRoles
            .Where(userRole => userRole.UserId == user.Id)
            .ToListAsync(cancellationToken);
        dbContext.UserRoles.RemoveRange(current.Where(userRole => !roleIds.Contains(userRole.RoleId)));
        foreach (var roleId in roleIds.Where(roleId => current.All(userRole => userRole.RoleId != roleId)))
        {
            dbContext.UserRoles.Add(new IdentityUserRole<Guid> { UserId = user.Id, RoleId = roleId });
        }
        audit.Record(
            AuditAction.SecurityEvent,
            nameof(MesUser),
            user.Id.ToString(),
            $"Roles of {user.UserName} set to: {string.Join(", ", request.Roles)}");
        await dbContext.SaveChangesAsync(cancellationToken);
        permissions.Invalidate(user.Id);
        return await ToDtoAsync(dbContext, user, clock, cancellationToken);
    }

    public async Task ResetMfaAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Users.Manage, cancellationToken);
        var user = await FindAsync(id, cancellationToken);
        await users.SetTwoFactorEnabledAsync(user, false);
        await users.ResetAuthenticatorKeyAsync(user);
        audit.Record(
            AuditAction.SecurityEvent,
            nameof(MesUser),
            user.Id.ToString(),
            $"MFA of {user.UserName} reset by administrator");
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<LoginAttemptDto>> GetLoginHistoryAsync(
        Guid? userId,
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Users.Read, cancellationToken);
        var loginAttemptQuery = dbContext.LoginAttempts
            .AsNoTracking()
            .Where(loginAttempt => loginAttempt.TenantId == Tenant);
        if (userId is { } userIdValue)
        {
            loginAttemptQuery = loginAttemptQuery.Where(loginAttempt => loginAttempt.UserId == userIdValue);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var searchPattern = QueryExtensions.LikePattern(page.Search);
            loginAttemptQuery = loginAttemptQuery.Where(loginAttempt => EF.Functions.Like(
                loginAttempt.UserName.ToUpper(),
                searchPattern,
                "\\"));
        }
        return await loginAttemptQuery.OrderByDescending(loginAttempt => loginAttempt.OccurredAtUtc)
            .Select(loginAttempt => new LoginAttemptDto(
                loginAttempt.Id,
                loginAttempt.UserId,
                loginAttempt.UserName,
                loginAttempt.Result,
                loginAttempt.Client,
                loginAttempt.IpAddress,
                loginAttempt.UserAgent,
                loginAttempt.OccurredAtUtc))
            .ToPagedAsync(page, cancellationToken);
    }

    public async Task<PagedResult<SessionDto>> GetSessionsAsync(
        Guid? userId,
        bool activeOnly,
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Users.ManageSessions, cancellationToken);
        var now = clock.UtcNow;
        var rowQuery = from userSession in dbContext.UserSessions.AsNoTracking()
                join mesUser in dbContext.Users.AsNoTracking() on userSession.UserId equals mesUser.Id
                where userSession.TenantId == Tenant
                select new { Session = userSession, mesUser.UserName };
        if (userId is { } userIdValue)
        {
            rowQuery = rowQuery.Where(row => row.Session.UserId == userIdValue);
        }
        if (activeOnly)
        {
            rowQuery = rowQuery.Where(row => row.Session.RevokedAtUtc == null && row.Session.ExpiresAtUtc > now);
        }
        return await rowQuery.OrderByDescending(row => row.Session.LastSeenAtUtc)
            .Select(row => new SessionDto(
                row.Session.Id,
                row.Session.UserId,
                row.UserName!,
                row.Session.Client,
                row.Session.IpAddress,
                row.Session.UserAgent,
                row.Session.CreatedAtUtc,
                row.Session.LastSeenAtUtc,
                row.Session.ExpiresAtUtc,
                row.Session.RevokedAtUtc,
                row.Session.RevokedBy,
                row.Session.RevokedAtUtc == null && row.Session.ExpiresAtUtc > now))
            .ToPagedAsync(page, cancellationToken);
    }

    public async Task RevokeSessionAsync(Guid sessionId, string reason, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Users.ManageSessions, cancellationToken);
        var session = await dbContext.UserSessions.FirstOrDefaultAsync(
            userSession => userSession.Id == sessionId && userSession.TenantId == Tenant,
            cancellationToken)
            ?? throw new NotFoundException("Session", sessionId);
        session.Revoke(
            guard.ActorName,
            string.IsNullOrWhiteSpace(reason) ? "Revoked by administrator" : reason,
            clock.UtcNow);
        audit.Record(AuditAction.SecurityEvent, "UserSession", session.Id.ToString(), $"Session revoked: {reason}");
        await dbContext.SaveChangesAsync(cancellationToken);
        cache.Remove(AuthenticationService.SessionKey(sessionId));
    }

    // ---- helpers ----------------------------------------------------------------------------------

    private async Task<MesUser> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        return await dbContext.Users.FirstOrDefaultAsync(
            mesUser => mesUser.Id == id && mesUser.TenantId == Tenant,
            cancellationToken)
            ?? throw new NotFoundException("User", id);
    }

    private async Task<List<Guid>> ResolveRolesAsync(IReadOnlyList<string>? names, CancellationToken cancellationToken)
    {
        var wanted = (names ?? []).Where(roleName => !string.IsNullOrWhiteSpace(roleName))
            .Select(roleName => roleName.Trim().ToUpperInvariant())
            .Distinct()
            .ToList();
        var roles = await dbContext.Roles
            .Where(mesRole => mesRole.TenantId == Tenant && wanted.Contains(mesRole.NormalizedName!))
            .Select(mesRole => new { mesRole.Id, mesRole.NormalizedName })
            .ToListAsync(cancellationToken);
        var unknown = wanted.Except(roles.Select(role => role.NormalizedName!)).ToList();
        if (unknown.Count > 0)
        {
            throw new ValidationFailedException("Roles", $"Unknown roles: {string.Join(", ", unknown)}.");
        }
        return roles.Select(role => role.Id).ToList();
    }

    /// <summary>A tenant must always keep at least one active System Administrator.</summary>
    private async Task EnsureNotLastAdministratorAsync(
        Guid userId,
        IReadOnlyCollection<Guid> newRoleIds,
        CancellationToken cancellationToken)
    {
        var adminRoleId = await dbContext.Roles
            .Where(mesRole => mesRole.TenantId == Tenant
                && mesRole.NormalizedName == SystemRoles.Administrator.ToUpperInvariant())
            .Select(mesRole => (Guid?)mesRole.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (adminRoleId is null || newRoleIds.Contains(adminRoleId.Value))
        {
            return;
        }
        var isAdmin = await dbContext.UserRoles.AnyAsync(
            userRole => userRole.UserId == userId && userRole.RoleId == adminRoleId,
            cancellationToken);
        if (!isAdmin)
        {
            return;
        }
        var anotherActiveAdministratorExists = await (from userRole in dbContext.UserRoles
                                 join mesUser in dbContext.Users on userRole.UserId equals mesUser.Id
                                 where userRole.RoleId == adminRoleId && mesUser.Id != userId && mesUser.IsActive
                                 select mesUser.Id).AnyAsync(cancellationToken);
        if (!anotherActiveAdministratorExists)
        {
            throw new ConflictException(
                "This is the last active System Administrator. Assign the role to someone else first.");
        }
    }

    private async Task RevokeAllSessionsAsync(Guid userId, string reason, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var sessions = await dbContext.UserSessions
            .Where(userSession => userSession.UserId == userId && userSession.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);
        foreach (var userSession in sessions)
        {
            userSession.Revoke(currentUser.UserName ?? "system", reason, now);
            cache.Remove(AuthenticationService.SessionKey(userSession.Id));
        }
    }

    private async Task<Dictionary<Guid, List<string>>> RolesByUserAsync(
        List<Guid> userIds,
        CancellationToken cancellationToken)
    {
        return (await (from userRole in dbContext.UserRoles.AsNoTracking()
                       join mesRole in dbContext.Roles.AsNoTracking() on userRole.RoleId equals mesRole.Id
                       where userIds.Contains(userRole.UserId)
                       select new { userRole.UserId, mesRole.Name }).ToListAsync(cancellationToken))
                .GroupBy(row => row.UserId).ToDictionary(
                    rowGroup => rowGroup.Key,
                    rowGroup => rowGroup.Select(row => row.Name!).OrderBy(roleName => roleName).ToList());
    }

    internal static async Task<UserDto> ToDtoAsync(
        MesDbContext database,
        MesUser mesUser,
        IClock clock,
        CancellationToken cancellationToken)
    {
        var roles = await (from userRole in database.UserRoles.AsNoTracking()
                           join mesRole in database.Roles.AsNoTracking() on userRole.RoleId equals mesRole.Id
                           where userRole.UserId == mesUser.Id
                           orderby mesRole.Name
                           select mesRole.Name!).ToListAsync(cancellationToken);
        return ToDto(mesUser, roles, clock.UtcNow);
    }

    private static UserDto ToDto(MesUser mesUser, IReadOnlyList<string> roles, DateTimeOffset now)
    {
        return new(
            mesUser.Id,
            mesUser.UserName!,
            mesUser.Email ?? "",
            mesUser.DisplayName,
            mesUser.PhoneNumber,
            mesUser.IsActive,
            mesUser.LockoutEnd is { } end && end > now,
            mesUser.TwoFactorEnabled,
            mesUser.MustChangePassword,
            mesUser.CreatedAtUtc,
            mesUser.LastLoginAtUtc,
            roles);
    }
}
