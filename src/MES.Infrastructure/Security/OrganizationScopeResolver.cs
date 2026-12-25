using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Application.Organization;
using MES.Domain.Audit;
using MES.Domain.Organization;
using MES.Infrastructure.Persistence;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Infrastructure.Security;

/// <summary>
/// Works out which organization units the current user may use. A user is restricted only when they have
/// grants (their own or through a role) and do not hold the view-all permission. Background work with no
/// signed-in user is never restricted.
/// </summary>
internal sealed class OrganizationScopeResolver(
    MesDbContext dbContext,
    ICurrentUser currentUser,
    IPermissionService permissionService) : IOrganizationScope
{
    private Task<OrganizationScope>? _cached;

    public Task<OrganizationScope> GetAsync(CancellationToken cancellationToken = default)
    {
        return _cached ??= ResolveAsync(cancellationToken);
    }

    private async Task<OrganizationScope> ResolveAsync(CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId || currentUser.TenantId is not { } tenantId)
        {
            return OrganizationScope.Unrestricted;
        }
        var permissions = await permissionService.GetPermissionsAsync(userId, cancellationToken);
        if (permissions.Contains(Permissions.Organization.ViewAll))
        {
            return OrganizationScope.Unrestricted;
        }

        var roleIds = await dbContext.UserRoles
            .AsNoTracking()
            .Where(userRole => userRole.UserId == userId)
            .Select(userRole => userRole.RoleId)
            .ToListAsync(cancellationToken);
        var grantedUnitIds = await dbContext.OrganizationAccessGrants
            .AsNoTracking()
            .Where(grant => grant.TenantId == tenantId
                && ((grant.SubjectKind == OrganizationAccessSubjectKind.User && grant.SubjectId == userId)
                    || (grant.SubjectKind == OrganizationAccessSubjectKind.Role && roleIds.Contains(grant.SubjectId))))
            .Select(grant => grant.UnitId)
            .ToListAsync(cancellationToken);
        if (grantedUnitIds.Count == 0)
        {
            return OrganizationScope.Unrestricted;
        }

        var rows = await OrganizationHierarchyReader.ReadAllAsync(dbContext, cancellationToken);
        return OrganizationHierarchyReader.BuildScope(rows, grantedUnitIds);
    }
}

internal sealed class OrganizationAccessService(
    MesDbContext dbContext,
    IAccessGuard guard,
    ICurrentUser currentUser,
    IOrganizationScope organizationScope,
    IPermissionService permissionService,
    IAuditTrail audit) : IOrganizationAccessService
{
    private Guid Tenant => currentUser.TenantId ?? throw new UnauthenticatedException();

    public async Task<IReadOnlyList<OrganizationAccessUnitDto>> ListAsync(
        OrganizationAccessSubjectKind subjectKind,
        Guid subjectId,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Organization.ManageAccess, cancellationToken);
        return await ReadUnitsAsync(subjectKind, subjectId, cancellationToken);
    }

    public async Task<IReadOnlyList<OrganizationAccessUnitDto>> SetAsync(
        OrganizationAccessSubjectKind subjectKind,
        Guid subjectId,
        SetOrganizationAccessRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Organization.ManageAccess, cancellationToken);
        await EnsureSubjectExistsAsync(subjectKind, subjectId, cancellationToken);

        var rows = await OrganizationHierarchyReader.ReadAllAsync(dbContext, cancellationToken);
        var rowsById = rows.ToDictionary(row => row.Id);
        var wanted = new Dictionary<Guid, OrganizationLevel>();
        foreach (var unitRef in request.Units)
        {
            if (!rowsById.TryGetValue(unitRef.UnitId, out var row) || row.Level != unitRef.Level)
            {
                throw new ValidationFailedException(
                    nameof(request.Units),
                    $"Organization unit {unitRef.UnitId} was not found.");
            }
            wanted[unitRef.UnitId] = row.Level;
        }

        var existing = await dbContext.OrganizationAccessGrants
            .Where(grant => grant.TenantId == Tenant && grant.SubjectKind == subjectKind && grant.SubjectId == subjectId)
            .ToListAsync(cancellationToken);
        dbContext.OrganizationAccessGrants.RemoveRange(existing.Where(grant => !wanted.ContainsKey(grant.UnitId)));
        var existingUnitIds = existing.Select(grant => grant.UnitId).ToHashSet();
        foreach (var (unitId, level) in wanted.Where(pair => !existingUnitIds.Contains(pair.Key)))
        {
            dbContext.OrganizationAccessGrants.Add(new OrganizationAccessGrant(Tenant, subjectKind, subjectId, level, unitId));
        }

        audit.Record(
            AuditAction.SecurityEvent,
            "OrganizationAccess",
            subjectId.ToString(),
            $"Organization access of {subjectKind.ToString().ToLowerInvariant()} set to {wanted.Count} unit(s).",
            new { subjectKind, units = wanted.Keys });
        await dbContext.SaveChangesAsync(cancellationToken);
        permissionService.InvalidateAll();
        return await ReadUnitsAsync(subjectKind, subjectId, cancellationToken);
    }

    public async Task<MyOrganizationAccessDto> GetMineAsync(CancellationToken cancellationToken = default)
    {
        var scope = await organizationScope.GetAsync(cancellationToken);
        if (!scope.IsRestricted || currentUser.UserId is not { } userId)
        {
            return new MyOrganizationAccessDto(false, []);
        }
        var roleIds = await dbContext.UserRoles
            .AsNoTracking()
            .Where(userRole => userRole.UserId == userId)
            .Select(userRole => userRole.RoleId)
            .ToListAsync(cancellationToken);
        var grantedUnitIds = await dbContext.OrganizationAccessGrants
            .AsNoTracking()
            .Where(grant => grant.TenantId == Tenant
                && ((grant.SubjectKind == OrganizationAccessSubjectKind.User && grant.SubjectId == userId)
                    || (grant.SubjectKind == OrganizationAccessSubjectKind.Role && roleIds.Contains(grant.SubjectId))))
            .Select(grant => grant.UnitId)
            .ToListAsync(cancellationToken);
        var rows = await OrganizationHierarchyReader.ReadAllAsync(dbContext, cancellationToken);
        var granted = rows
            .Where(row => grantedUnitIds.Contains(row.Id))
            .OrderBy(row => row.Level).ThenBy(row => row.Code)
            .Select(row => new OrganizationAccessUnitDto(row.Level, row.Id, row.Code, row.Name))
            .ToList();
        return new MyOrganizationAccessDto(true, granted);
    }

    private async Task<IReadOnlyList<OrganizationAccessUnitDto>> ReadUnitsAsync(
        OrganizationAccessSubjectKind subjectKind,
        Guid subjectId,
        CancellationToken cancellationToken)
    {
        var unitIds = await dbContext.OrganizationAccessGrants
            .AsNoTracking()
            .Where(grant => grant.TenantId == Tenant && grant.SubjectKind == subjectKind && grant.SubjectId == subjectId)
            .Select(grant => grant.UnitId)
            .ToListAsync(cancellationToken);
        var rows = await OrganizationHierarchyReader.ReadAllAsync(dbContext, cancellationToken);
        return rows
            .Where(row => unitIds.Contains(row.Id))
            .OrderBy(row => row.Level).ThenBy(row => row.Code)
            .Select(row => new OrganizationAccessUnitDto(row.Level, row.Id, row.Code, row.Name))
            .ToList();
    }

    private async Task EnsureSubjectExistsAsync(
        OrganizationAccessSubjectKind subjectKind,
        Guid subjectId,
        CancellationToken cancellationToken)
    {
        var exists = subjectKind == OrganizationAccessSubjectKind.Role
            ? await dbContext.Roles.AnyAsync(mesRole => mesRole.Id == subjectId && mesRole.TenantId == Tenant, cancellationToken)
            : await dbContext.Users.AnyAsync(mesUser => mesUser.Id == subjectId && mesUser.TenantId == Tenant, cancellationToken);
        if (!exists)
        {
            throw new NotFoundException(subjectKind.ToString(), subjectId);
        }
    }
}
