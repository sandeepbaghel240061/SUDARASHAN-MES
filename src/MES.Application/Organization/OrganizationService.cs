using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Common;
using MES.Domain.Organization;
using MES.Shared.Paging;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Application.Organization;

public interface IOrganizationService
{
    Task<IReadOnlyList<OrganizationNode>> GetTreeAsync(bool includeInactive, CancellationToken ct = default);
    Task<PagedResult<OrganizationUnitDto>> ListAsync(OrganizationLevel level, Guid? parentId, PageRequest page, CancellationToken ct = default);
    Task<OrganizationUnitDto> GetAsync(OrganizationLevel level, Guid id, CancellationToken ct = default);
    Task<OrganizationUnitDto> CreateAsync(OrganizationUnitRequest request, CancellationToken ct = default);
    Task<OrganizationUnitDto> UpdateAsync(OrganizationLevel level, Guid id, OrganizationUnitRequest request, CancellationToken ct = default);
    Task<OrganizationUnitDto> SetActiveAsync(OrganizationLevel level, Guid id, bool active, CancellationToken ct = default);
    Task DeleteAsync(OrganizationLevel level, Guid id, CancellationToken ct = default);
}

/// <summary>
/// Manages the organization hierarchy: Company → Business unit / Plant → Factory / Department / Warehouse
/// → Production area → Production line → Work center → Workstation / Machine, and Warehouse → Storage location.
/// Rules: parents must exist and be active; codes are unique within their parent; a unit with active
/// children cannot be deactivated; a unit with children cannot be deleted.
/// </summary>
internal sealed class OrganizationService(IApplicationDbContext db, IAccessGuard guard) : IOrganizationService
{
    public async Task<IReadOnlyList<OrganizationNode>> GetTreeAsync(bool includeInactive, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Organization.Read, ct);

        var rows = new List<(Guid Id, OrganizationLevel Level, Guid? Parent, string Code, string Name, bool Active)>();

        // Explicit projections keep each query a simple single-table select.
        rows.AddRange((await db.Companies.AsNoTracking().Select(e => new { e.Id, e.Code, e.Name, e.IsActive }).ToListAsync(ct)).Select(i => (i.Id, OrganizationLevel.Company, (Guid?)null, i.Code, i.Name, i.IsActive)));
        rows.AddRange((await db.BusinessUnits.AsNoTracking().Select(e => new { e.Id, P = e.CompanyId, e.Code, e.Name, e.IsActive }).ToListAsync(ct)).Select(i => (i.Id, OrganizationLevel.BusinessUnit, (Guid?)i.P, i.Code, i.Name, i.IsActive)));
        rows.AddRange((await db.Plants.AsNoTracking().Select(e => new { e.Id, P = e.CompanyId, e.Code, e.Name, e.IsActive }).ToListAsync(ct)).Select(i => (i.Id, OrganizationLevel.Plant, (Guid?)i.P, i.Code, i.Name, i.IsActive)));
        rows.AddRange((await db.Factories.AsNoTracking().Select(e => new { e.Id, P = e.PlantId, e.Code, e.Name, e.IsActive }).ToListAsync(ct)).Select(i => (i.Id, OrganizationLevel.Factory, (Guid?)i.P, i.Code, i.Name, i.IsActive)));
        rows.AddRange((await db.Departments.AsNoTracking().Select(e => new { e.Id, P = e.PlantId, e.Code, e.Name, e.IsActive }).ToListAsync(ct)).Select(i => (i.Id, OrganizationLevel.Department, (Guid?)i.P, i.Code, i.Name, i.IsActive)));
        rows.AddRange((await db.Warehouses.AsNoTracking().Select(e => new { e.Id, P = e.PlantId, e.Code, e.Name, e.IsActive }).ToListAsync(ct)).Select(i => (i.Id, OrganizationLevel.Warehouse, (Guid?)i.P, i.Code, i.Name, i.IsActive)));
        rows.AddRange((await db.ProductionAreas.AsNoTracking().Select(e => new { e.Id, P = e.FactoryId, e.Code, e.Name, e.IsActive }).ToListAsync(ct)).Select(i => (i.Id, OrganizationLevel.ProductionArea, (Guid?)i.P, i.Code, i.Name, i.IsActive)));
        rows.AddRange((await db.ProductionLines.AsNoTracking().Select(e => new { e.Id, P = e.ProductionAreaId, e.Code, e.Name, e.IsActive }).ToListAsync(ct)).Select(i => (i.Id, OrganizationLevel.ProductionLine, (Guid?)i.P, i.Code, i.Name, i.IsActive)));
        rows.AddRange((await db.WorkCenters.AsNoTracking().Select(e => new { e.Id, P = e.ProductionLineId, e.Code, e.Name, e.IsActive }).ToListAsync(ct)).Select(i => (i.Id, OrganizationLevel.WorkCenter, (Guid?)i.P, i.Code, i.Name, i.IsActive)));
        rows.AddRange((await db.Workstations.AsNoTracking().Select(e => new { e.Id, P = e.WorkCenterId, e.Code, e.Name, e.IsActive }).ToListAsync(ct)).Select(i => (i.Id, OrganizationLevel.Workstation, (Guid?)i.P, i.Code, i.Name, i.IsActive)));
        rows.AddRange((await db.Machines.AsNoTracking().Select(e => new { e.Id, P = e.WorkCenterId, e.Code, e.Name, e.IsActive }).ToListAsync(ct)).Select(i => (i.Id, OrganizationLevel.Machine, (Guid?)i.P, i.Code, i.Name, i.IsActive)));
        // Storage locations nest under their parent location when they have one, otherwise under the warehouse.
        rows.AddRange((await db.StorageLocations.AsNoTracking().Select(e => new { e.Id, P = e.ParentLocationId ?? e.WarehouseId, e.Code, e.Name, e.IsActive }).ToListAsync(ct)).Select(i => (i.Id, OrganizationLevel.StorageLocation, (Guid?)i.P, i.Code, i.Name, i.IsActive)));

        if (!includeInactive) rows = rows.Where(r => r.Active).ToList();
        var byParent = rows.Where(r => r.Parent is not null).ToLookup(r => r.Parent!.Value);

        OrganizationNode Build((Guid Id, OrganizationLevel Level, Guid? Parent, string Code, string Name, bool Active) r) =>
            new(r.Id, r.Level, r.Code, r.Name, r.Active,
                byParent[r.Id].OrderBy(c => c.Level).ThenBy(c => c.Code).Select(Build).ToList());

        return rows.Where(r => r.Level == OrganizationLevel.Company).OrderBy(r => r.Code).Select(Build).ToList();
    }

    public async Task<PagedResult<OrganizationUnitDto>> ListAsync(OrganizationLevel level, Guid? parentId, PageRequest page, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Organization.Read, ct);
        var query = Units(level).AsNoTracking();
        if (parentId is { } p) query = query.Where(ParentFilter(level, p));
        if (!page.IncludeInactive) query = query.Where(u => u.IsActive);
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            query = query.Where(u => EF.Functions.Like(u.Code, pattern, "\\") || EF.Functions.Like(u.Name.ToUpper(), pattern, "\\"));
        }
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(u => u.Code).Skip(page.Skip).Take(page.SafePageSize).ToListAsync(ct);
        return new PagedResult<OrganizationUnitDto>(items.Select(ToDto).ToList(), total, page.SafePage, page.SafePageSize);
    }

    public async Task<OrganizationUnitDto> GetAsync(OrganizationLevel level, Guid id, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Organization.Read, ct);
        return ToDto(await FindAsync(level, id, ct));
    }

    public async Task<OrganizationUnitDto> CreateAsync(OrganizationUnitRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Organization.Manage, ct);

        var parentLevel = OrganizationLevels.ParentOf(r.Level);
        Guid parentId = Guid.Empty;
        if (parentLevel is { } pl)
        {
            parentId = r.ParentId ?? throw new ValidationFailedException(nameof(r.ParentId), $"A {OrganizationLevels.DisplayName(r.Level)} must belong to a {OrganizationLevels.DisplayName(pl)}.");
            var parent = await FindAsync(pl, parentId, ct);
            if (!parent.IsActive) throw new ConflictException($"{OrganizationLevels.DisplayName(pl)} {parent.Code} is inactive; activate it before adding to it.");
        }

        OrganizationUnit unit = r.Level switch
        {
            OrganizationLevel.Company => new Company(r.Code, r.Name, r.Description, r.LegalName ?? r.Name, r.CountryCode ?? "", r.CurrencyCode ?? "", r.TimeZoneId ?? "", r.DefaultCulture ?? "en-US"),
            OrganizationLevel.BusinessUnit => new BusinessUnit(parentId, r.Code, r.Name, r.Description),
            OrganizationLevel.Plant => await NewPlantAsync(parentId, r, ct),
            OrganizationLevel.Factory => new Factory(parentId, r.Code, r.Name, r.Description),
            OrganizationLevel.Department => new Department(parentId, r.Code, r.Name, r.Description, r.CostCenter),
            OrganizationLevel.ProductionArea => new ProductionArea(parentId, r.Code, r.Name, r.Description),
            OrganizationLevel.ProductionLine => new ProductionLine(parentId, r.Code, r.Name, r.Description, r.Mode ?? ManufacturingMode.Discrete, r.TaktTimeSeconds),
            OrganizationLevel.WorkCenter => new WorkCenter(parentId, r.Code, r.Name, r.Description, r.CapacityPerHour, r.CostCenter),
            OrganizationLevel.Workstation => new Workstation(parentId, r.Code, r.Name, r.Description),
            OrganizationLevel.Machine => new Machine(parentId, await CheckWorkstationAsync(parentId, r.WorkstationId, ct), r.Code, r.Name, r.Description, r.MachineType, r.Manufacturer, r.Model, r.SerialNumber, r.CommissionedOn),
            OrganizationLevel.Warehouse => new Warehouse(parentId, r.Code, r.Name, r.Description, r.WarehouseType ?? WarehouseType.General),
            OrganizationLevel.StorageLocation => new StorageLocation(parentId, await CheckParentLocationAsync(parentId, r.ParentLocationId, null, ct), r.Code, r.Name, r.Description, r.StorageLocationType ?? StorageLocationType.Bin, r.IsBlocked ?? false),
            _ => throw new ValidationFailedException(nameof(r.Level), "Unknown organization level."),
        };

        if (await CodeExistsAsync(r.Level, parentId, unit.Code, null, ct))
            throw new ConflictException(r.Level == OrganizationLevel.Company || r.Level == OrganizationLevel.Machine
                ? $"A {OrganizationLevels.DisplayName(r.Level)} with code {unit.Code} already exists."
                : $"A {OrganizationLevels.DisplayName(r.Level)} with code {unit.Code} already exists in this {OrganizationLevels.DisplayName(parentLevel!.Value)}.");

        Add(unit);
        await db.SaveChangesAsync(ct);
        return ToDto(unit);
    }

    public async Task<OrganizationUnitDto> UpdateAsync(OrganizationLevel level, Guid id, OrganizationUnitRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Organization.Manage, ct);
        var unit = await FindAsync(level, id, ct, track: true);
        if (r.Version is { } v) db.ExpectVersion(unit, v);

        switch (unit)
        {
            case Company c:
                c.Update(r.Name, r.Description, r.LegalName ?? c.LegalName, r.CountryCode ?? c.CountryCode, r.CurrencyCode ?? c.CurrencyCode, r.TimeZoneId ?? c.TimeZoneId, r.DefaultCulture ?? c.DefaultCulture);
                break;
            case Plant p:
                await CheckBusinessUnitAsync(p.CompanyId, r.BusinessUnitId, ct);
                p.Update(r.BusinessUnitId, r.Name, r.Description, r.TimeZoneId ?? p.TimeZoneId, r.CurrencyCode, r.Address, r.City, r.CountryCode ?? p.CountryCode, r.Industry ?? p.Industry);
                break;
            case Department d:
                d.Update(r.Name, r.Description, r.CostCenter);
                break;
            case ProductionLine l:
                l.Update(r.Name, r.Description, r.Mode ?? l.Mode, r.TaktTimeSeconds);
                break;
            case WorkCenter w:
                w.Update(r.Name, r.Description, r.CapacityPerHour, r.CostCenter);
                break;
            case Machine m:
                m.Update(await CheckWorkstationAsync(m.WorkCenterId, r.WorkstationId, ct), r.Name, r.Description, r.MachineType, r.Manufacturer, r.Model, r.SerialNumber, r.CommissionedOn);
                break;
            case Warehouse wh:
                wh.Update(r.Name, r.Description, r.WarehouseType ?? wh.Type);
                break;
            case StorageLocation s:
                s.Update(await CheckParentLocationAsync(s.WarehouseId, r.ParentLocationId, s.Id, ct), r.Name, r.Description, r.StorageLocationType ?? s.Type, r.IsBlocked ?? s.IsBlocked);
                break;
            default:
                unit.Rename(r.Name, r.Description);
                break;
        }

        await db.SaveChangesAsync(ct);
        return ToDto(unit);
    }

    public async Task<OrganizationUnitDto> SetActiveAsync(OrganizationLevel level, Guid id, bool active, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Organization.Manage, ct);
        var unit = await FindAsync(level, id, ct, track: true);
        if (active)
        {
            if (OrganizationLevels.ParentOf(level) is { } pl && unit.ParentId is { } pid)
            {
                var parent = await FindAsync(pl, pid, ct);
                if (!parent.IsActive) throw new ConflictException($"Activate {OrganizationLevels.DisplayName(pl)} {parent.Code} first.");
            }
            unit.Activate();
        }
        else
        {
            var activeChild = await FirstChildAsync(level, id, activeOnly: true, ct);
            if (activeChild is not null)
                throw new ConflictException($"{unit.Code} still has active {OrganizationLevels.DisplayName(activeChild.Level).ToLowerInvariant()} {activeChild.Code}. Deactivate its children first.");
            unit.Deactivate();
        }
        await db.SaveChangesAsync(ct);
        return ToDto(unit);
    }

    public async Task DeleteAsync(OrganizationLevel level, Guid id, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Organization.Manage, ct);
        var unit = await FindAsync(level, id, ct, track: true);
        var child = await FirstChildAsync(level, id, activeOnly: false, ct);
        if (child is not null)
            throw new ConflictException($"{unit.Code} cannot be deleted because it contains {OrganizationLevels.DisplayName(child.Level).ToLowerInvariant()} {child.Code}.");
        Remove(unit);
        await db.SaveChangesAsync(ct);
    }

    // ---- helpers -------------------------------------------------------------------------------

    private IQueryable<OrganizationUnit> Units(OrganizationLevel level) => level switch
    {
        OrganizationLevel.Company => db.Companies,
        OrganizationLevel.BusinessUnit => db.BusinessUnits,
        OrganizationLevel.Plant => db.Plants,
        OrganizationLevel.Factory => db.Factories,
        OrganizationLevel.Department => db.Departments,
        OrganizationLevel.ProductionArea => db.ProductionAreas,
        OrganizationLevel.ProductionLine => db.ProductionLines,
        OrganizationLevel.WorkCenter => db.WorkCenters,
        OrganizationLevel.Workstation => db.Workstations,
        OrganizationLevel.Machine => db.Machines,
        OrganizationLevel.Warehouse => db.Warehouses,
        OrganizationLevel.StorageLocation => db.StorageLocations,
        _ => throw new ArgumentOutOfRangeException(nameof(level)),
    };

    private void Add(OrganizationUnit unit)
    {
        switch (unit)
        {
            case Company e: db.Companies.Add(e); break;
            case BusinessUnit e: db.BusinessUnits.Add(e); break;
            case Plant e: db.Plants.Add(e); break;
            case Factory e: db.Factories.Add(e); break;
            case Department e: db.Departments.Add(e); break;
            case ProductionArea e: db.ProductionAreas.Add(e); break;
            case ProductionLine e: db.ProductionLines.Add(e); break;
            case WorkCenter e: db.WorkCenters.Add(e); break;
            case Workstation e: db.Workstations.Add(e); break;
            case Machine e: db.Machines.Add(e); break;
            case Warehouse e: db.Warehouses.Add(e); break;
            case StorageLocation e: db.StorageLocations.Add(e); break;
        }
    }

    private void Remove(OrganizationUnit unit)
    {
        switch (unit)
        {
            case Company e: db.Companies.Remove(e); break;
            case BusinessUnit e: db.BusinessUnits.Remove(e); break;
            case Plant e: db.Plants.Remove(e); break;
            case Factory e: db.Factories.Remove(e); break;
            case Department e: db.Departments.Remove(e); break;
            case ProductionArea e: db.ProductionAreas.Remove(e); break;
            case ProductionLine e: db.ProductionLines.Remove(e); break;
            case WorkCenter e: db.WorkCenters.Remove(e); break;
            case Workstation e: db.Workstations.Remove(e); break;
            case Machine e: db.Machines.Remove(e); break;
            case Warehouse e: db.Warehouses.Remove(e); break;
            case StorageLocation e: db.StorageLocations.Remove(e); break;
        }
    }

    private async Task<OrganizationUnit> FindAsync(OrganizationLevel level, Guid id, CancellationToken ct, bool track = false)
    {
        var q = Units(level);
        if (!track) q = q.AsNoTracking();
        return await q.FirstOrDefaultAsync(u => u.Id == id, ct)
            ?? throw new NotFoundException(OrganizationLevels.DisplayName(level), id);
    }

    private static System.Linq.Expressions.Expression<Func<OrganizationUnit, bool>> ParentFilter(OrganizationLevel level, Guid parentId) => level switch
    {
        OrganizationLevel.Company => u => false,
        OrganizationLevel.BusinessUnit => u => ((BusinessUnit)u).CompanyId == parentId,
        OrganizationLevel.Plant => u => ((Plant)u).CompanyId == parentId,
        OrganizationLevel.Factory => u => ((Factory)u).PlantId == parentId,
        OrganizationLevel.Department => u => ((Department)u).PlantId == parentId,
        OrganizationLevel.ProductionArea => u => ((ProductionArea)u).FactoryId == parentId,
        OrganizationLevel.ProductionLine => u => ((ProductionLine)u).ProductionAreaId == parentId,
        OrganizationLevel.WorkCenter => u => ((WorkCenter)u).ProductionLineId == parentId,
        OrganizationLevel.Workstation => u => ((Workstation)u).WorkCenterId == parentId,
        OrganizationLevel.Machine => u => ((Machine)u).WorkCenterId == parentId,
        OrganizationLevel.Warehouse => u => ((Warehouse)u).PlantId == parentId,
        OrganizationLevel.StorageLocation => u => ((StorageLocation)u).WarehouseId == parentId,
        _ => throw new ArgumentOutOfRangeException(nameof(level)),
    };

    private async Task<bool> CodeExistsAsync(OrganizationLevel level, Guid parentId, string code, Guid? excludeId, CancellationToken ct)
    {
        var q = Units(level).AsNoTracking().Where(u => u.Code == code);
        // Companies and machines are unique per tenant; everything else is unique within its parent.
        if (level is not (OrganizationLevel.Company or OrganizationLevel.Machine)) q = q.Where(ParentFilter(level, parentId));
        if (excludeId is { } ex) q = q.Where(u => u.Id != ex);
        return await q.AnyAsync(ct);
    }

    private async Task<OrganizationUnit?> FirstChildAsync(OrganizationLevel level, Guid id, bool activeOnly, CancellationToken ct)
    {
        foreach (var childLevel in OrganizationLevels.ChildrenOf(level))
        {
            var q = Units(childLevel).AsNoTracking().Where(ParentFilter(childLevel, id));
            if (activeOnly) q = q.Where(u => u.IsActive);
            var child = await q.OrderBy(u => u.Code).FirstOrDefaultAsync(ct);
            if (child is not null) return child;
        }
        // Plants may also reference a business unit; that link blocks deactivation/deletion too.
        if (level == OrganizationLevel.BusinessUnit)
        {
            var q = db.Plants.AsNoTracking().Where(p => p.BusinessUnitId == id);
            if (activeOnly) q = q.Where(p => p.IsActive);
            var plant = await q.FirstOrDefaultAsync(ct);
            if (plant is not null) return plant;
        }
        return null;
    }

    private async Task<Plant> NewPlantAsync(Guid companyId, OrganizationUnitRequest r, CancellationToken ct)
    {
        await CheckBusinessUnitAsync(companyId, r.BusinessUnitId, ct);
        var company = await db.Companies.AsNoTracking().FirstAsync(c => c.Id == companyId, ct);
        return new Plant(companyId, r.BusinessUnitId, r.Code, r.Name, r.Description, r.TimeZoneId ?? company.TimeZoneId, r.CurrencyCode,
            r.Address, r.City, r.CountryCode ?? company.CountryCode, r.Industry ?? IndustryType.General);
    }

    private async Task CheckBusinessUnitAsync(Guid companyId, Guid? businessUnitId, CancellationToken ct)
    {
        if (businessUnitId is null) return;
        var ok = await db.BusinessUnits.AnyAsync(b => b.Id == businessUnitId && b.CompanyId == companyId, ct);
        if (!ok) throw new ValidationFailedException(nameof(OrganizationUnitRequest.BusinessUnitId), "The business unit must belong to the same company.");
    }

    private async Task<Guid?> CheckWorkstationAsync(Guid workCenterId, Guid? workstationId, CancellationToken ct)
    {
        if (workstationId is null) return null;
        var ok = await db.Workstations.AnyAsync(w => w.Id == workstationId && w.WorkCenterId == workCenterId, ct);
        if (!ok) throw new ValidationFailedException(nameof(OrganizationUnitRequest.WorkstationId), "The workstation must belong to the machine's work center.");
        return workstationId;
    }

    private async Task<Guid?> CheckParentLocationAsync(Guid warehouseId, Guid? parentLocationId, Guid? selfId, CancellationToken ct)
    {
        if (parentLocationId is null) return null;
        if (parentLocationId == selfId) throw new DomainException("A storage location cannot be its own parent.");
        var locations = await db.StorageLocations.AsNoTracking().Where(s => s.WarehouseId == warehouseId)
            .Select(s => new { s.Id, s.ParentLocationId }).ToListAsync(ct);
        if (locations.All(l => l.Id != parentLocationId))
            throw new ValidationFailedException(nameof(OrganizationUnitRequest.ParentLocationId), "The parent location must be in the same warehouse.");
        if (selfId is { } self)
        {
            // Walk up from the proposed parent; reaching ourselves would create a cycle.
            var parents = locations.ToDictionary(l => l.Id, l => l.ParentLocationId);
            for (Guid? cursor = parentLocationId; cursor is { } c; cursor = parents.GetValueOrDefault(c))
                if (c == self) throw new DomainException("That parent would create a cycle of storage locations.");
        }
        return parentLocationId;
    }

    internal static OrganizationUnitDto ToDto(OrganizationUnit u)
    {
        var dto = new OrganizationUnitDto
        {
            Id = u.Id, Level = u.Level, ParentId = u.ParentId, Code = u.Code, Name = u.Name, Description = u.Description,
            IsActive = u.IsActive, Version = u.Version,
        };
        return u switch
        {
            Company c => dto with { LegalName = c.LegalName, CountryCode = c.CountryCode, CurrencyCode = c.CurrencyCode, TimeZoneId = c.TimeZoneId, DefaultCulture = c.DefaultCulture },
            Plant p => dto with { BusinessUnitId = p.BusinessUnitId, TimeZoneId = p.TimeZoneId, CurrencyCode = p.CurrencyCode, Address = p.Address, City = p.City, CountryCode = p.CountryCode, Industry = p.Industry },
            Department d => dto with { CostCenter = d.CostCenter },
            ProductionLine l => dto with { Mode = l.Mode, TaktTimeSeconds = l.TaktTimeSeconds },
            WorkCenter w => dto with { CapacityPerHour = w.CapacityPerHour, CostCenter = w.CostCenter },
            Machine m => dto with { WorkstationId = m.WorkstationId, MachineType = m.MachineType, Manufacturer = m.Manufacturer, Model = m.Model, SerialNumber = m.SerialNumber, CommissionedOn = m.CommissionedOn },
            Warehouse wh => dto with { WarehouseType = wh.Type },
            StorageLocation s => dto with { ParentLocationId = s.ParentLocationId, StorageLocationType = s.Type, IsBlocked = s.IsBlocked },
            _ => dto,
        };
    }
}
