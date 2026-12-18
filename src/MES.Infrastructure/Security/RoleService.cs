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

internal sealed class RoleService(MesDbContext db, IAccessGuard guard, ICurrentUser currentUser, IPermissionService permissions, IAuditTrail audit) : IRoleService
{
    private Guid Tenant => currentUser.TenantId ?? throw new UnauthenticatedException();

    public async Task<IReadOnlyList<RoleDto>> ListAsync(CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Roles.Read, ct);
        var roles = await db.Roles.AsNoTracking().Where(r => r.TenantId == Tenant).OrderBy(r => r.Name).ToListAsync(ct);
        var ids = roles.Select(r => r.Id).ToList();
        var claims = await db.RoleClaims.AsNoTracking().Where(c => ids.Contains(c.RoleId) && c.ClaimType == Permissions.ClaimType)
            .Select(c => new { c.RoleId, c.ClaimValue }).ToListAsync(ct);
        var counts = await db.UserRoles.AsNoTracking().Where(ur => ids.Contains(ur.RoleId)).GroupBy(ur => ur.RoleId)
            .Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);
        return roles.Select(r => new RoleDto(r.Id, r.Name!, r.Description, r.IsSystemRole, counts.GetValueOrDefault(r.Id),
            claims.Where(c => c.RoleId == r.Id).Select(c => c.ClaimValue!).OrderBy(x => x).ToList())).ToList();
    }

    public async Task<RoleDto> CreateAsync(RoleRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Roles.Manage, ct);
        var name = (r.Name ?? "").Trim();
        if (name.Length is < 2 or > 100) throw new ValidationFailedException("Name", "Role name must be 2 to 100 characters.");
        if (await db.Roles.AnyAsync(x => x.TenantId == Tenant && x.NormalizedName == name.ToUpperInvariant(), ct))
            throw new ConflictException($"Role {name} already exists.");
        var role = new MesRole(name) { TenantId = Tenant, NormalizedName = name.ToUpperInvariant(), Description = r.Description?.Trim(), ConcurrencyStamp = Guid.NewGuid().ToString() };
        db.Roles.Add(role);
        await db.SaveChangesAsync(ct);
        return (await ListAsync(ct)).Single(x => x.Id == role.Id);
    }

    public async Task<RoleDto> UpdateAsync(Guid id, RoleRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Roles.Manage, ct);
        var role = await FindAsync(id, ct);
        var name = (r.Name ?? "").Trim();
        if (!string.Equals(name, role.Name, StringComparison.Ordinal))
        {
            if (role.IsSystemRole) throw new ConflictException("System roles cannot be renamed.");
            if (await db.Roles.AnyAsync(x => x.TenantId == Tenant && x.NormalizedName == name.ToUpperInvariant() && x.Id != id, ct))
                throw new ConflictException($"Role {name} already exists.");
            role.Name = name;
            role.NormalizedName = name.ToUpperInvariant();
        }
        role.Description = r.Description?.Trim();
        await db.SaveChangesAsync(ct);
        return (await ListAsync(ct)).Single(x => x.Id == role.Id);
    }

    public async Task<RoleDto> SetPermissionsAsync(Guid id, SetPermissionsRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Roles.Manage, ct);
        var role = await FindAsync(id, ct);
        if (role.Name == SystemRoles.Administrator) throw new ConflictException("The System Administrator role always has every permission.");
        var wanted = (r.Permissions ?? []).Distinct().ToList();
        var unknown = wanted.Where(p => !Permissions.IsKnown(p)).ToList();
        if (unknown.Count > 0) throw new ValidationFailedException("Permissions", $"Unknown permissions: {string.Join(", ", unknown)}.");

        var existing = await db.RoleClaims.Where(c => c.RoleId == id && c.ClaimType == Permissions.ClaimType).ToListAsync(ct);
        db.RoleClaims.RemoveRange(existing.Where(c => !wanted.Contains(c.ClaimValue!)));
        foreach (var p in wanted.Where(p => existing.All(c => c.ClaimValue != p)))
            db.RoleClaims.Add(new IdentityRoleClaim<Guid> { RoleId = id, ClaimType = Permissions.ClaimType, ClaimValue = p });
        audit.Record(AuditAction.SecurityEvent, nameof(MesRole), role.Id.ToString(), $"Permissions of role {role.Name} set to: {string.Join(", ", wanted.OrderBy(x => x))}");
        await db.SaveChangesAsync(ct);
        permissions.InvalidateAll();
        return (await ListAsync(ct)).Single(x => x.Id == role.Id);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Roles.Manage, ct);
        var role = await FindAsync(id, ct);
        if (role.IsSystemRole) throw new ConflictException("System roles cannot be deleted.");
        if (await db.UserRoles.AnyAsync(ur => ur.RoleId == id, ct)) throw new ConflictException($"Role {role.Name} is still assigned to users.");
        db.RoleClaims.RemoveRange(await db.RoleClaims.Where(c => c.RoleId == id).ToListAsync(ct));
        db.Roles.Remove(role);
        await db.SaveChangesAsync(ct);
        permissions.InvalidateAll();
    }

    private async Task<MesRole> FindAsync(Guid id, CancellationToken ct)
        => await db.Roles.FirstOrDefaultAsync(r => r.Id == id && r.TenantId == Tenant, ct) ?? throw new NotFoundException("Role", id);
}
