using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Application.Security;
using MES.Domain.Audit;
using MES.Infrastructure.Identity;
using MES.Infrastructure.Persistence;
using MES.Shared.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MES.Infrastructure.Security;

internal sealed class RoleService(
    MesDbContext dbContext,
    IAccessGuard guard,
    ICurrentUser currentUser,
    IPermissionService permissions,
    IAuditTrail audit) : IRoleService
{
    private Guid Tenant => currentUser.TenantId ?? throw new UnauthenticatedException();

    public async Task<IReadOnlyList<RoleDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Roles.Read, cancellationToken);
        var roles = await dbContext.Roles
            .AsNoTracking()
            .Where(mesRole => mesRole.TenantId == Tenant)
            .OrderBy(mesRole => mesRole.Name)
            .ToListAsync(cancellationToken);
        var ids = roles.Select(mesRole => mesRole.Id).ToList();
        var claims = await dbContext.RoleClaims
            .AsNoTracking()
            .Where(roleClaim => ids.Contains(roleClaim.RoleId) && roleClaim.ClaimType == Permissions.ClaimType)
            .Select(roleClaim => new { roleClaim.RoleId, roleClaim.ClaimValue })
            .ToListAsync(cancellationToken);
        var counts = await dbContext.UserRoles
            .AsNoTracking()
            .Where(userRole => ids.Contains(userRole.RoleId))
            .GroupBy(userRole => userRole.RoleId)
            .Select(userRole => new { userRole.Key, Count = userRole.Count() })
            .ToDictionaryAsync(userRole => userRole.Key, userRole => userRole.Count, cancellationToken);
        return roles
            .Select(mesRole => new RoleDto(
                mesRole.Id,
                mesRole.Name!,
                mesRole.Description,
                mesRole.IsSystemRole,
                counts.GetValueOrDefault(mesRole.Id),
                claims
                .Where(claim => claim.RoleId == mesRole.Id)
                .Select(claim => claim.ClaimValue!)
                .OrderBy(claim => claim)
                .ToList()))
            .ToList();
    }

    public async Task<RoleDto> CreateAsync(RoleRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Roles.Manage, cancellationToken);
        var name = (request.Name ?? "").Trim();
        if (name.Length is < 2 or > 100)
        {
            throw new ValidationFailedException("Name", "Role name must be 2 to 100 characters.");
        }
        if (await dbContext.Roles.AnyAsync(
            mesRole => mesRole.TenantId == Tenant && mesRole.NormalizedName == name.ToUpperInvariant(),
            cancellationToken))
        {
            throw new ConflictException($"Role {name} already exists.");
        }
        var role = new MesRole(name)
        {
            TenantId = Tenant,
            NormalizedName = name.ToUpperInvariant(),
            Description = request.Description?.Trim(),
            ConcurrencyStamp = Guid.NewGuid().ToString()
        };
        dbContext.Roles.Add(role);
        await dbContext.SaveChangesAsync(cancellationToken);
        return (await ListAsync(cancellationToken)).Single(roleDto => roleDto.Id == role.Id);
    }

    public async Task<RoleDto> UpdateAsync(Guid id, RoleRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Roles.Manage, cancellationToken);
        var role = await FindAsync(id, cancellationToken);
        var name = (request.Name ?? "").Trim();
        if (!string.Equals(name, role.Name, StringComparison.Ordinal))
        {
            if (role.IsSystemRole)
            {
                throw new ConflictException("System roles cannot be renamed.");
            }
            if (await dbContext.Roles.AnyAsync(
                mesRole => mesRole.TenantId == Tenant
                    && mesRole.NormalizedName == name.ToUpperInvariant()
                    && mesRole.Id != id,
                cancellationToken))
            {
                throw new ConflictException($"Role {name} already exists.");
            }
            role.Name = name;
            role.NormalizedName = name.ToUpperInvariant();
        }
        role.Description = request.Description?.Trim();
        await dbContext.SaveChangesAsync(cancellationToken);
        return (await ListAsync(cancellationToken)).Single(roleDto => roleDto.Id == role.Id);
    }

    public async Task<RoleDto> SetPermissionsAsync(
        Guid id,
        SetPermissionsRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Roles.Manage, cancellationToken);
        var role = await FindAsync(id, cancellationToken);
        if (role.Name == SystemRoles.Administrator)
        {
            throw new ConflictException("The System Administrator role always has every permission.");
        }
        var wanted = (request.Permissions ?? []).Distinct().ToList();
        var unknown = wanted.Where(permission => !Permissions.IsKnown(permission)).ToList();
        if (unknown.Count > 0)
        {
            throw new ValidationFailedException("Permissions", $"Unknown permissions: {string.Join(", ", unknown)}.");
        }

        var existing = await dbContext.RoleClaims
            .Where(roleClaim => roleClaim.RoleId == id && roleClaim.ClaimType == Permissions.ClaimType)
            .ToListAsync(cancellationToken);
        dbContext.RoleClaims.RemoveRange(existing.Where(roleClaim => !wanted.Contains(roleClaim.ClaimValue!)));
        foreach (var permission in wanted.Where(
            permission => existing.All(roleClaim => roleClaim.ClaimValue != permission)))
        {
            dbContext.RoleClaims.Add(new IdentityRoleClaim<Guid>
            {
                RoleId = id,
                ClaimType = Permissions.ClaimType,
                ClaimValue = permission
            });
        }
        audit.Record(
            AuditAction.SecurityEvent,
            nameof(MesRole),
            role.Id.ToString(),
            $"Permissions of role {role.Name} set to: {string.Join(", ", wanted.OrderBy(permission => permission))}");
        await dbContext.SaveChangesAsync(cancellationToken);
        permissions.InvalidateAll();
        return (await ListAsync(cancellationToken)).Single(roleDto => roleDto.Id == role.Id);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Roles.Manage, cancellationToken);
        var role = await FindAsync(id, cancellationToken);
        if (role.IsSystemRole)
        {
            throw new ConflictException("System roles cannot be deleted.");
        }
        if (await dbContext.UserRoles.AnyAsync(userRole => userRole.RoleId == id, cancellationToken))
        {
            throw new ConflictException($"Role {role.Name} is still assigned to users.");
        }
        dbContext.RoleClaims.RemoveRange(await dbContext.RoleClaims
            .Where(roleClaim => roleClaim.RoleId == id)
            .ToListAsync(cancellationToken));
        dbContext.Roles.Remove(role);
        await dbContext.SaveChangesAsync(cancellationToken);
        permissions.InvalidateAll();
    }

    private async Task<MesRole> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        return await dbContext.Roles.FirstOrDefaultAsync(
            mesRole => mesRole.Id == id && mesRole.TenantId == Tenant,
            cancellationToken)
            ?? throw new NotFoundException("Role", id);
    }
}
