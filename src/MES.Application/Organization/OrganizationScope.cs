using MES.Application.Abstractions;
using MES.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace MES.Application.Organization;

/// <summary>
/// The organization units the current user may work with. Visible units include the path above the granted
/// units, so the tree can be shown; manageable units are the granted units and everything below them.
/// </summary>
public sealed class OrganizationScope
{
    private readonly IReadOnlySet<Guid> _visibleUnitIds;
    private readonly IReadOnlySet<Guid> _manageableUnitIds;

    public OrganizationScope(bool isRestricted, IReadOnlySet<Guid> visibleUnitIds, IReadOnlySet<Guid> manageableUnitIds)
    {
        IsRestricted = isRestricted;
        _visibleUnitIds = visibleUnitIds;
        _manageableUnitIds = manageableUnitIds;
    }

    public static OrganizationScope Unrestricted { get; } =
        new(false, new HashSet<Guid>(), new HashSet<Guid>());

    public bool IsRestricted { get; }

    public IReadOnlyCollection<Guid> VisibleUnitIds => _visibleUnitIds.ToList();

    public bool CanSee(Guid unitId) => !IsRestricted || _visibleUnitIds.Contains(unitId);

    public bool CanManage(Guid unitId) => !IsRestricted || _manageableUnitIds.Contains(unitId);
}

/// <summary>Resolves the organization scope of the current user (once per request).</summary>
public interface IOrganizationScope
{
    Task<OrganizationScope> GetAsync(CancellationToken cancellationToken = default);
}

/// <summary>One organization unit with its parent, read from every level in a single pass.</summary>
public sealed record OrganizationUnitRow(
    Guid Id,
    OrganizationLevel Level,
    Guid? ParentId,
    string Code,
    string Name,
    bool IsActive);

public static class OrganizationHierarchyReader
{
    /// <summary>Reads every organization unit of every level with explicit, simple projections.</summary>
    public static async Task<List<OrganizationUnitRow>> ReadAllAsync(
        IApplicationDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var rows = new List<OrganizationUnitRow>();

        foreach (var company in await dbContext.Companies.AsNoTracking()
            .Select(unit => new { unit.Id, unit.Code, unit.Name, unit.IsActive }).ToListAsync(cancellationToken))
        {
            rows.Add(new(company.Id, OrganizationLevel.Company, null, company.Code, company.Name, company.IsActive));
        }
        foreach (var unit in await dbContext.BusinessUnits.AsNoTracking()
            .Select(unit => new { unit.Id, Parent = unit.CompanyId, unit.Code, unit.Name, unit.IsActive }).ToListAsync(cancellationToken))
        {
            rows.Add(new(unit.Id, OrganizationLevel.BusinessUnit, unit.Parent, unit.Code, unit.Name, unit.IsActive));
        }
        foreach (var unit in await dbContext.Plants.AsNoTracking()
            .Select(unit => new { unit.Id, Parent = unit.CompanyId, unit.Code, unit.Name, unit.IsActive }).ToListAsync(cancellationToken))
        {
            rows.Add(new(unit.Id, OrganizationLevel.Plant, unit.Parent, unit.Code, unit.Name, unit.IsActive));
        }
        foreach (var unit in await dbContext.Factories.AsNoTracking()
            .Select(unit => new { unit.Id, Parent = unit.PlantId, unit.Code, unit.Name, unit.IsActive }).ToListAsync(cancellationToken))
        {
            rows.Add(new(unit.Id, OrganizationLevel.Factory, unit.Parent, unit.Code, unit.Name, unit.IsActive));
        }
        foreach (var unit in await dbContext.Departments.AsNoTracking()
            .Select(unit => new { unit.Id, Parent = unit.PlantId, unit.Code, unit.Name, unit.IsActive }).ToListAsync(cancellationToken))
        {
            rows.Add(new(unit.Id, OrganizationLevel.Department, unit.Parent, unit.Code, unit.Name, unit.IsActive));
        }
        foreach (var unit in await dbContext.Warehouses.AsNoTracking()
            .Select(unit => new { unit.Id, Parent = unit.PlantId, unit.Code, unit.Name, unit.IsActive }).ToListAsync(cancellationToken))
        {
            rows.Add(new(unit.Id, OrganizationLevel.Warehouse, unit.Parent, unit.Code, unit.Name, unit.IsActive));
        }
        foreach (var unit in await dbContext.ProductionAreas.AsNoTracking()
            .Select(unit => new { unit.Id, Parent = unit.FactoryId, unit.Code, unit.Name, unit.IsActive }).ToListAsync(cancellationToken))
        {
            rows.Add(new(unit.Id, OrganizationLevel.ProductionArea, unit.Parent, unit.Code, unit.Name, unit.IsActive));
        }
        foreach (var unit in await dbContext.ProductionLines.AsNoTracking()
            .Select(unit => new { unit.Id, Parent = unit.ProductionAreaId, unit.Code, unit.Name, unit.IsActive }).ToListAsync(cancellationToken))
        {
            rows.Add(new(unit.Id, OrganizationLevel.ProductionLine, unit.Parent, unit.Code, unit.Name, unit.IsActive));
        }
        foreach (var unit in await dbContext.WorkCenters.AsNoTracking()
            .Select(unit => new { unit.Id, Parent = unit.ProductionLineId, unit.Code, unit.Name, unit.IsActive }).ToListAsync(cancellationToken))
        {
            rows.Add(new(unit.Id, OrganizationLevel.WorkCenter, unit.Parent, unit.Code, unit.Name, unit.IsActive));
        }
        foreach (var unit in await dbContext.Workstations.AsNoTracking()
            .Select(unit => new { unit.Id, Parent = unit.WorkCenterId, unit.Code, unit.Name, unit.IsActive }).ToListAsync(cancellationToken))
        {
            rows.Add(new(unit.Id, OrganizationLevel.Workstation, unit.Parent, unit.Code, unit.Name, unit.IsActive));
        }
        foreach (var unit in await dbContext.Machines.AsNoTracking()
            .Select(unit => new { unit.Id, Parent = unit.WorkCenterId, unit.Code, unit.Name, unit.IsActive }).ToListAsync(cancellationToken))
        {
            rows.Add(new(unit.Id, OrganizationLevel.Machine, unit.Parent, unit.Code, unit.Name, unit.IsActive));
        }
        // Storage locations nest under their parent location when they have one, otherwise under the warehouse.
        foreach (var unit in await dbContext.StorageLocations.AsNoTracking()
            .Select(unit => new { unit.Id, Parent = unit.ParentLocationId ?? unit.WarehouseId, unit.Code, unit.Name, unit.IsActive })
            .ToListAsync(cancellationToken))
        {
            rows.Add(new(unit.Id, OrganizationLevel.StorageLocation, unit.Parent, unit.Code, unit.Name, unit.IsActive));
        }
        return rows;
    }

    /// <summary>Builds the scope from granted unit ids: manageable = grants and below, visible = that plus the path above.</summary>
    public static OrganizationScope BuildScope(IReadOnlyList<OrganizationUnitRow> rows, IEnumerable<Guid> grantedUnitIds)
    {
        var byId = rows.ToDictionary(row => row.Id);
        var childrenByParent = rows.Where(row => row.ParentId is not null).ToLookup(row => row.ParentId!.Value);

        var manageable = new HashSet<Guid>();
        var pending = new Stack<Guid>(grantedUnitIds.Where(byId.ContainsKey));
        while (pending.Count > 0)
        {
            var unitId = pending.Pop();
            if (!manageable.Add(unitId))
            {
                continue;
            }
            foreach (var child in childrenByParent[unitId])
            {
                pending.Push(child.Id);
            }
        }

        var visible = new HashSet<Guid>(manageable);
        foreach (var unitId in manageable.ToList())
        {
            var parentId = byId[unitId].ParentId;
            while (parentId is { } ancestorId && byId.TryGetValue(ancestorId, out var ancestor) && visible.Add(ancestorId))
            {
                parentId = ancestor.ParentId;
            }
        }
        return new OrganizationScope(true, visible, manageable);
    }
}
