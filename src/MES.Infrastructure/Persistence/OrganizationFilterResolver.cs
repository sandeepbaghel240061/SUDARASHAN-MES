using System.Collections.Concurrent;
using MES.Application.Organization;
using MES.Domain.Organization;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Infrastructure.Persistence;

/// <summary>
/// What the organization filter of one user looks like: the units the roles allow (role scope), the unit the
/// user picked in the header (selection) and the resulting set of units whose data is shown and may be saved.
/// </summary>
public sealed class OrganizationFilterState
{
    public static OrganizationFilterState Off { get; } = new();

    /// <summary>False when the user sees and saves everything (no role restriction and nothing picked).</summary>
    public bool Active { get; init; }

    /// <summary>Units whose data is shown and may be written. Nullable because data columns can be empty.</summary>
    public List<Guid?> UnitIds { get; init; } = [];

    /// <summary>The scope given by roles/grants alone (not narrowed by the header selection).</summary>
    public OrganizationScope RoleScope { get; init; } = OrganizationScope.Unrestricted;

    /// <summary>The plant of the selection, used to fill in an empty plant on new data.</summary>
    public Guid? SelectedPlantId { get; init; }
}

/// <summary>
/// Works out the <see cref="OrganizationFilterState"/> with plain synchronous queries on a separate context,
/// because EF Core needs the filter values while it builds a query. The hierarchy is cached for a few seconds.
/// </summary>
internal static class OrganizationFilterResolver
{
    /// <summary>Every organization unit of the tenant, ignoring the header selection and role restriction.</summary>
    public static List<OrganizationUnitRow> HierarchyFor(DbContextOptions<MesDbContext> options, Guid tenantId)
    {
        using var reader = new MesDbContext(options);
        return LoadHierarchy(reader, tenantId);
    }

    private static readonly TimeSpan HierarchyLifetime = TimeSpan.FromSeconds(15);
    private static readonly ConcurrentDictionary<Guid, (DateTimeOffset LoadedAt, List<OrganizationUnitRow> Rows)> HierarchyCache = new();

    public static void ClearCache() => HierarchyCache.Clear();

    public static OrganizationFilterState Resolve(
        DbContextOptions<MesDbContext> options,
        Guid? tenantId,
        Guid? userId)
    {
        if (tenantId is not { } tenant || userId is not { } user)
        {
            return OrganizationFilterState.Off;
        }
        using var reader = new MesDbContext(options);

        var roleIds = reader.UserRoles.AsNoTracking()
            .Where(userRole => userRole.UserId == user)
            .Select(userRole => userRole.RoleId)
            .ToList();
        var seesAll = reader.RoleClaims.AsNoTracking().Any(roleClaim =>
            roleIds.Contains(roleClaim.RoleId)
            && roleClaim.ClaimType == Permissions.ClaimType
            && roleClaim.ClaimValue == Permissions.Organization.ViewAll);

        var grantedUnitIds = seesAll
            ? []
            : reader.OrganizationAccessGrants.AsNoTracking()
                .Where(grant => grant.TenantId == tenant
                    && ((grant.SubjectKind == OrganizationAccessSubjectKind.User && grant.SubjectId == user)
                        || (grant.SubjectKind == OrganizationAccessSubjectKind.Role && roleIds.Contains(grant.SubjectId))))
                .Select(grant => grant.UnitId)
                .ToList();
        var selection = reader.UserWorkingContexts.AsNoTracking()
            .FirstOrDefault(context => context.TenantId == tenant && context.UserId == user);
        var selectedUnitId = selection?.FactoryId ?? selection?.PlantId ?? selection?.CompanyId;

        if (grantedUnitIds.Count == 0 && selectedUnitId is null)
        {
            return OrganizationFilterState.Off;
        }

        var rows = LoadHierarchy(reader, tenant);
        var roleScope = grantedUnitIds.Count == 0
            ? OrganizationScope.Unrestricted
            : OrganizationHierarchyReader.BuildScope(rows, grantedUnitIds);

        HashSet<Guid>? selectionSet = null;
        Guid? selectedPlantId = null;
        if (selectedUnitId is { } selectedId && rows.Any(row => row.Id == selectedId) && roleScope.CanSee(selectedId))
        {
            selectionSet = SelectionSet(rows, selectedId, out selectedPlantId);
            if (roleScope.IsRestricted)
            {
                selectionSet.IntersectWith(roleScope.VisibleUnitIds);
            }
        }
        if (selectionSet is null && !roleScope.IsRestricted)
        {
            return OrganizationFilterState.Off;
        }

        var unitIds = selectionSet is not null ? selectionSet : roleScope.VisibleUnitIds.ToHashSet();
        return new OrganizationFilterState
        {
            Active = true,
            UnitIds = unitIds.Select(unitId => (Guid?)unitId).ToList(),
            RoleScope = roleScope,
            SelectedPlantId = selectedPlantId,
        };
    }

    /// <summary>The picked unit, everything under it and the path above it. For a factory, also the plant's departments and warehouses.</summary>
    private static HashSet<Guid> SelectionSet(IReadOnlyList<OrganizationUnitRow> rows, Guid selectedId, out Guid? plantId)
    {
        var byId = rows.ToDictionary(row => row.Id);
        var childrenByParent = rows.Where(row => row.ParentId is not null).ToLookup(row => row.ParentId!.Value);
        var set = new HashSet<Guid>();

        void AddSubtree(Guid unitId)
        {
            var pending = new Stack<Guid>();
            pending.Push(unitId);
            while (pending.Count > 0)
            {
                var current = pending.Pop();
                if (!set.Add(current))
                {
                    continue;
                }
                foreach (var child in childrenByParent[current])
                {
                    pending.Push(child.Id);
                }
            }
        }

        AddSubtree(selectedId);
        plantId = null;
        var ancestorId = byId[selectedId].ParentId;
        while (ancestorId is { } currentAncestor && byId.TryGetValue(currentAncestor, out var ancestor))
        {
            set.Add(currentAncestor);
            if (ancestor.Level == OrganizationLevel.Plant)
            {
                plantId = currentAncestor;
            }
            ancestorId = ancestor.ParentId;
        }
        if (byId[selectedId].Level == OrganizationLevel.Plant)
        {
            plantId = selectedId;
        }
        if (byId[selectedId].Level == OrganizationLevel.Factory && plantId is { } ownPlant)
        {
            foreach (var sibling in childrenByParent[ownPlant]
                .Where(row => row.Level is OrganizationLevel.Department or OrganizationLevel.Warehouse))
            {
                AddSubtree(sibling.Id);
            }
        }
        return set;
    }

    private static List<OrganizationUnitRow> LoadHierarchy(MesDbContext reader, Guid tenantId)
    {
        if (HierarchyCache.TryGetValue(tenantId, out var cached) && DateTimeOffset.UtcNow - cached.LoadedAt < HierarchyLifetime)
        {
            return cached.Rows;
        }
        var rows = new List<OrganizationUnitRow>();
        void Add<TUnit>(DbSet<TUnit> set, OrganizationLevel level, Func<TUnit, Guid?> parentOf)
            where TUnit : OrganizationUnit
        {
            foreach (var unit in set.IgnoreQueryFilters().AsNoTracking().Where(unit => EF.Property<Guid>(unit, "TenantId") == tenantId).ToList())
            {
                rows.Add(new OrganizationUnitRow(unit.Id, level, parentOf(unit), unit.Code, unit.Name, unit.IsActive));
            }
        }
        Add(reader.Companies, OrganizationLevel.Company, _ => null);
        Add(reader.BusinessUnits, OrganizationLevel.BusinessUnit, unit => unit.CompanyId);
        Add(reader.Plants, OrganizationLevel.Plant, unit => unit.CompanyId);
        Add(reader.Factories, OrganizationLevel.Factory, unit => unit.PlantId);
        Add(reader.Departments, OrganizationLevel.Department, unit => unit.PlantId);
        Add(reader.Warehouses, OrganizationLevel.Warehouse, unit => unit.PlantId);
        Add(reader.ProductionAreas, OrganizationLevel.ProductionArea, unit => unit.FactoryId);
        Add(reader.ProductionLines, OrganizationLevel.ProductionLine, unit => unit.ProductionAreaId);
        Add(reader.WorkCenters, OrganizationLevel.WorkCenter, unit => unit.ProductionLineId);
        Add(reader.Workstations, OrganizationLevel.Workstation, unit => unit.WorkCenterId);
        Add(reader.Machines, OrganizationLevel.Machine, unit => unit.WorkCenterId);
        Add(reader.StorageLocations, OrganizationLevel.StorageLocation, unit => unit.ParentLocationId ?? unit.WarehouseId);
        HierarchyCache[tenantId] = (DateTimeOffset.UtcNow, rows);
        return rows;
    }
}
