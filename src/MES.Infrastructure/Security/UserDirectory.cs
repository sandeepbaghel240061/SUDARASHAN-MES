using MES.Application.Abstractions;
using MES.Infrastructure.Persistence;
using MES.Notification;
using Microsoft.EntityFrameworkCore;

namespace MES.Infrastructure.Security;

internal sealed class UserDirectory(MesDbContext dbContext, ITenantContext tenantContext) : IUserDirectory, IUserDirectoryEmails
{
    public async Task<IReadOnlyList<DirectoryUser>> ActiveUsersInRoleAsync(
        string roleName,
        CancellationToken cancellationToken = default)
    {
        var tenantId = tenantContext.TenantId ?? Guid.Empty;
        var normalizedRoleName = roleName.Trim().ToUpperInvariant();
        var roleIds = await dbContext.Roles
            .AsNoTracking()
            .Where(role => role.TenantId == tenantId && role.NormalizedName == normalizedRoleName)
            .Select(role => role.Id)
            .ToListAsync(cancellationToken);
        if (roleIds.Count == 0)
        {
            return [];
        }
        var userIdsInRole = dbContext.UserRoles
            .Where(userRole => roleIds.Contains(userRole.RoleId))
            .Select(userRole => userRole.UserId);
        var users = await dbContext.Users
            .AsNoTracking()
            .Where(user => user.TenantId == tenantId && user.IsActive && userIdsInRole.Contains(user.Id))
            .OrderBy(user => user.UserName)
            .Select(user => new DirectoryUser(user.Id, user.UserName!, user.DisplayName, user.Email))
            .ToListAsync(cancellationToken);
        return users;
    }

    public async Task<IReadOnlyList<string>> RoleNamesAsync(CancellationToken cancellationToken = default)
    {
        var tenantId = tenantContext.TenantId ?? Guid.Empty;
        var roleNames = await dbContext.Roles
            .AsNoTracking()
            .Where(role => role.TenantId == tenantId)
            .OrderBy(role => role.Name)
            .Select(role => role.Name!)
            .ToListAsync(cancellationToken);
        return roleNames;
    }

    public async Task<IReadOnlyList<string>> RoleNamesOfUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var tenantId = tenantContext.TenantId ?? Guid.Empty;
        var roleIdsOfUser = dbContext.UserRoles
            .Where(userRole => userRole.UserId == userId)
            .Select(userRole => userRole.RoleId);
        var roleNames = await dbContext.Roles
            .AsNoTracking()
            .Where(role => role.TenantId == tenantId && roleIdsOfUser.Contains(role.Id))
            .OrderBy(role => role.Name)
            .Select(role => role.Name!)
            .ToListAsync(cancellationToken);
        return roleNames;
    }

    public async Task<IReadOnlyDictionary<Guid, string?>> EmailsAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default)
    {
        var tenantId = tenantContext.TenantId ?? Guid.Empty;
        var emailByUser = await dbContext.Users
            .AsNoTracking()
            .Where(user => user.TenantId == tenantId && userIds.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, user => user.Email, cancellationToken);
        return emailByUser;
    }
}
