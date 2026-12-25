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
    Task<IReadOnlyList<OrganizationNode>> GetTreeAsync(
        bool includeInactive,
        CancellationToken cancellationToken = default);

    Task<PagedResult<OrganizationUnitDto>> ListAsync(
        OrganizationLevel level,
        Guid? parentId,
        PageRequest page,
        CancellationToken cancellationToken = default);

    Task<OrganizationUnitDto> GetAsync(OrganizationLevel level, Guid id, CancellationToken cancellationToken = default);

    Task<OrganizationUnitDto> CreateAsync(
        OrganizationUnitRequest request,
        CancellationToken cancellationToken = default);

    Task<OrganizationUnitDto> UpdateAsync(
        OrganizationLevel level,
        Guid id,
        OrganizationUnitRequest request,
        CancellationToken cancellationToken = default);

    Task<OrganizationUnitDto> SetActiveAsync(
        OrganizationLevel level,
        Guid id,
        bool active,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(OrganizationLevel level, Guid id, CancellationToken cancellationToken = default);
}

/// <summary>
/// Manages the organization hierarchy: Company → Business unit / Plant → Factory / Department / Warehouse
/// → Production area → Production line → Work center → Workstation / Machine, and Warehouse → Storage location.
/// Rules: parents must exist and be active; codes are unique within their parent; a unit with active
/// children cannot be deactivated; a unit with children cannot be deleted.
/// </summary>
internal sealed class OrganizationService(
    IApplicationDbContext dbContext,
    IAccessGuard guard,
    MES.Application.Licensing.ILicenceLimitGate licenceLimitGate) : IOrganizationService
{
    public async Task<IReadOnlyList<OrganizationNode>> GetTreeAsync(
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Organization.Read, cancellationToken);

        var rows = new List<(Guid Id, OrganizationLevel Level, Guid? Parent, string Code, string Name, bool Active)>();

        // Explicit projections keep each query a simple single-table select.
        rows.AddRange((await dbContext.Companies
            .AsNoTracking()
            .Select(company => new { company.Id, company.Code, company.Name, company.IsActive })
            .ToListAsync(cancellationToken)).Select(
                company =>
                    (company.Id, OrganizationLevel.Company, (Guid?)null, company.Code, company.Name, company.IsActive)));
        rows.AddRange((await dbContext.BusinessUnits
            .AsNoTracking()
            .Select(businessUnit => new
            {
                businessUnit.Id,
                P = businessUnit.CompanyId,
                businessUnit.Code,
                businessUnit.Name,
                businessUnit.IsActive
            })
            .ToListAsync(cancellationToken)).Select(
                businessUnit =>
                    (businessUnit.Id, OrganizationLevel.BusinessUnit, (Guid?)businessUnit.P, businessUnit.Code, businessUnit.Name, businessUnit.IsActive)));
        rows.AddRange((await dbContext.Plants
            .AsNoTracking()
            .Select(plant => new { plant.Id, P = plant.CompanyId, plant.Code, plant.Name, plant.IsActive })
            .ToListAsync(cancellationToken)).Select(
                plant => (plant.Id, OrganizationLevel.Plant, (Guid?)plant.P, plant.Code, plant.Name, plant.IsActive)));
        rows.AddRange((await dbContext.Factories
            .AsNoTracking()
            .Select(factory => new { factory.Id, P = factory.PlantId, factory.Code, factory.Name, factory.IsActive })
            .ToListAsync(cancellationToken)).Select(
                factory =>
                    (factory.Id, OrganizationLevel.Factory, (Guid?)factory.P, factory.Code, factory.Name, factory.IsActive)));
        rows.AddRange((await dbContext.Departments
            .AsNoTracking()
            .Select(department => new
            {
                department.Id,
                P = department.PlantId,
                department.Code,
                department.Name,
                department.IsActive
            })
            .ToListAsync(cancellationToken)).Select(
                department =>
                    (department.Id, OrganizationLevel.Department, (Guid?)department.P, department.Code, department.Name, department.IsActive)));
        rows.AddRange((await dbContext.Warehouses
            .AsNoTracking()
            .Select(warehouse => new
            {
                warehouse.Id,
                P = warehouse.PlantId,
                warehouse.Code,
                warehouse.Name,
                warehouse.IsActive
            })
            .ToListAsync(cancellationToken)).Select(
                warehouse =>
                    (warehouse.Id, OrganizationLevel.Warehouse, (Guid?)warehouse.P, warehouse.Code, warehouse.Name, warehouse.IsActive)));
        rows.AddRange((await dbContext.ProductionAreas
            .AsNoTracking()
            .Select(productionArea => new
            {
                productionArea.Id,
                P = productionArea.FactoryId,
                productionArea.Code,
                productionArea.Name,
                productionArea.IsActive
            })
            .ToListAsync(cancellationToken)).Select(
                productionArea =>
                    (productionArea.Id, OrganizationLevel.ProductionArea, (Guid?)productionArea.P, productionArea.Code, productionArea.Name, productionArea.IsActive)));
        rows.AddRange((await dbContext.ProductionLines
            .AsNoTracking()
            .Select(productionLine => new
            {
                productionLine.Id,
                P = productionLine.ProductionAreaId,
                productionLine.Code,
                productionLine.Name,
                productionLine.IsActive
            })
            .ToListAsync(cancellationToken)).Select(
                productionLine =>
                    (productionLine.Id, OrganizationLevel.ProductionLine, (Guid?)productionLine.P, productionLine.Code, productionLine.Name, productionLine.IsActive)));
        rows.AddRange((await dbContext.WorkCenters
            .AsNoTracking()
            .Select(workCenter => new
            {
                workCenter.Id,
                P = workCenter.ProductionLineId,
                workCenter.Code,
                workCenter.Name,
                workCenter.IsActive
            })
            .ToListAsync(cancellationToken)).Select(
                workCenter =>
                    (workCenter.Id, OrganizationLevel.WorkCenter, (Guid?)workCenter.P, workCenter.Code, workCenter.Name, workCenter.IsActive)));
        rows.AddRange((await dbContext.Workstations
            .AsNoTracking()
            .Select(workstation => new
            {
                workstation.Id,
                P = workstation.WorkCenterId,
                workstation.Code,
                workstation.Name,
                workstation.IsActive
            })
            .ToListAsync(cancellationToken)).Select(
                workstation =>
                    (workstation.Id, OrganizationLevel.Workstation, (Guid?)workstation.P, workstation.Code, workstation.Name, workstation.IsActive)));
        rows.AddRange((await dbContext.Machines
            .AsNoTracking()
            .Select(machine => new
            {
                machine.Id,
                P = machine.WorkCenterId,
                machine.Code,
                machine.Name,
                machine.IsActive
            })
            .ToListAsync(cancellationToken)).Select(
                machine =>
                    (machine.Id, OrganizationLevel.Machine, (Guid?)machine.P, machine.Code, machine.Name, machine.IsActive)));
        // Storage locations nest under their parent location when they have one, otherwise under the warehouse.
        rows.AddRange((await dbContext.StorageLocations
            .AsNoTracking()
            .Select(storageLocation => new
            {
                storageLocation.Id,
                P = storageLocation.ParentLocationId ?? storageLocation.WarehouseId,
                storageLocation.Code,
                storageLocation.Name,
                storageLocation.IsActive
            })
            .ToListAsync(cancellationToken)).Select(
                storageLocation =>
                    (storageLocation.Id, OrganizationLevel.StorageLocation, (Guid?)storageLocation.P, storageLocation.Code, storageLocation.Name, storageLocation.IsActive)));

        if (!includeInactive)
        {
            rows = rows.Where(row => row.Active).ToList();
        }
        var byParent = rows.Where(row => row.Parent is not null).ToLookup(row => row.Parent!.Value);

        OrganizationNode Build((Guid Id, OrganizationLevel Level, Guid? Parent, string Code, string Name, bool Active) unitRow)
        {
            return new(unitRow.Id, unitRow.Level, unitRow.Code, unitRow.Name, unitRow.Active,
                    byParent[unitRow.Id]
                        .OrderBy(childRow => childRow.Level)
                        .ThenBy(childRow => childRow.Code)
                        .Select(Build)
                        .ToList());
        }

        return rows
            .Where(row => row.Level == OrganizationLevel.Company)
            .OrderBy(row => row.Code)
            .Select(Build)
            .ToList();
    }

    public async Task<PagedResult<OrganizationUnitDto>> ListAsync(
        OrganizationLevel level,
        Guid? parentId,
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Organization.Read, cancellationToken);
        var query = Units(level).AsNoTracking();
        if (parentId is { } parentIdValue)
        {
            query = query.Where(ParentFilter(level, parentIdValue));
        }
        if (!page.IncludeInactive)
        {
            query = query.Where(organizationUnit => organizationUnit.IsActive);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            query = query.Where(organizationUnit => EF.Functions.Like(organizationUnit.Code, pattern, "\\")
                || EF.Functions.Like(organizationUnit.Name.ToUpper(), pattern, "\\"));
        }
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(organizationUnit => organizationUnit.Code)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .ToListAsync(cancellationToken);
        return new PagedResult<OrganizationUnitDto>(
            items.Select(ToDto).ToList(),
            total,
            page.SafePage,
            page.SafePageSize);
    }

    public async Task<OrganizationUnitDto> GetAsync(
        OrganizationLevel level,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Organization.Read, cancellationToken);
        return ToDto(await FindAsync(level, id, cancellationToken));
    }

    public async Task<OrganizationUnitDto> CreateAsync(
        OrganizationUnitRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Organization.Manage, cancellationToken);
        await EnsureLicenceAllowsAddingAsync(request.Level, cancellationToken);

        var parentLevel = OrganizationLevels.ParentOf(request.Level);
        Guid parentId = Guid.Empty;
        if (parentLevel is { } parentLevelValue)
        {
            parentId = request.ParentId
                ?? throw new ValidationFailedException(
                    nameof(request.ParentId),
                    $"A {OrganizationLevels.DisplayName(request.Level)} must belong to a {OrganizationLevels.DisplayName(parentLevelValue)}.");
            var parent = await FindAsync(parentLevelValue, parentId, cancellationToken);
            if (!parent.IsActive)
            {
                throw new ConflictException(
                    $"{OrganizationLevels.DisplayName(parentLevelValue)} {parent.Code} is inactive; activate it before adding to it.");
            }
        }

        OrganizationUnit unit = request.Level switch
        {
            OrganizationLevel.Company => new Company(
                request.Code,
                request.Name,
                request.Description,
                request.LegalName ?? request.Name,
                request.CountryCode ?? "",
                request.CurrencyCode ?? "",
                request.TimeZoneId ?? "",
                request.DefaultCulture ?? "en-US"),
            OrganizationLevel.BusinessUnit => new BusinessUnit(
                parentId,
                request.Code,
                request.Name,
                request.Description),
            OrganizationLevel.Plant => await NewPlantAsync(parentId, request, cancellationToken),
            OrganizationLevel.Factory => new Factory(parentId, request.Code, request.Name, request.Description),
            OrganizationLevel.Department => new Department(
                parentId,
                request.Code,
                request.Name,
                request.Description,
                request.CostCenter),
            OrganizationLevel.ProductionArea => new ProductionArea(
                parentId,
                request.Code,
                request.Name,
                request.Description),
            OrganizationLevel.ProductionLine => new ProductionLine(
                parentId,
                request.Code,
                request.Name,
                request.Description,
                request.Mode ?? ManufacturingMode.Discrete,
                request.TaktTimeSeconds),
            OrganizationLevel.WorkCenter => new WorkCenter(
                parentId,
                request.Code,
                request.Name,
                request.Description,
                request.CapacityPerHour,
                request.CostCenter),
            OrganizationLevel.Workstation => new Workstation(parentId, request.Code, request.Name, request.Description),
            OrganizationLevel.Machine => new Machine(
                parentId,
                await CheckWorkstationAsync(parentId, request.WorkstationId, cancellationToken),
                request.Code,
                request.Name,
                request.Description,
                request.MachineType,
                request.Manufacturer,
                request.Model,
                request.SerialNumber,
                request.CommissionedOn),
            OrganizationLevel.Warehouse => new Warehouse(
                parentId,
                request.Code,
                request.Name,
                request.Description,
                request.WarehouseType ?? WarehouseType.General),
            OrganizationLevel.StorageLocation => new StorageLocation(
                parentId,
                await CheckParentLocationAsync(parentId, request.ParentLocationId, null, cancellationToken),
                request.Code,
                request.Name,
                request.Description,
                request.StorageLocationType ?? StorageLocationType.Bin,
                request.IsBlocked ?? false),
            _ => throw new ValidationFailedException(nameof(request.Level), "Unknown organization level."),
        };

        if (await CodeExistsAsync(request.Level, parentId, unit.Code, null, cancellationToken))
        {
            throw new ConflictException(request.Level == OrganizationLevel.Company
                || request.Level == OrganizationLevel.Machine
                ? $"A {OrganizationLevels.DisplayName(request.Level)} with code {unit.Code} already exists."
                : $"A {OrganizationLevels.DisplayName(request.Level)} with code {unit.Code} already exists in this {OrganizationLevels.DisplayName(parentLevel!.Value)}.");
        }

        Add(unit);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(unit);
    }

    public async Task<OrganizationUnitDto> UpdateAsync(
        OrganizationLevel level,
        Guid id,
        OrganizationUnitRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Organization.Manage, cancellationToken);
        var unit = await FindAsync(level, id, cancellationToken, track: true);
        if (request.Version is { } version)
        {
            dbContext.ExpectVersion(unit, version);
        }

        switch (unit)
        {
            case Company company:
                company.Update(
                    request.Name,
                    request.Description,
                    request.LegalName ?? company.LegalName,
                    request.CountryCode ?? company.CountryCode,
                    request.CurrencyCode ?? company.CurrencyCode,
                    request.TimeZoneId ?? company.TimeZoneId,
                    request.DefaultCulture ?? company.DefaultCulture);
                break;
            case Plant plant:
                await CheckBusinessUnitAsync(plant.CompanyId, request.BusinessUnitId, cancellationToken);
                plant.Update(
                    request.BusinessUnitId,
                    request.Name,
                    request.Description,
                    request.TimeZoneId ?? plant.TimeZoneId,
                    request.CurrencyCode,
                    request.Address,
                    request.City,
                    request.CountryCode ?? plant.CountryCode,
                    request.Industry ?? plant.Industry);
                break;
            case Department department:
                department.Update(request.Name, request.Description, request.CostCenter);
                break;
            case ProductionLine productionLine:
                productionLine.Update(
                    request.Name,
                    request.Description,
                    request.Mode ?? productionLine.Mode,
                    request.TaktTimeSeconds);
                break;
            case WorkCenter workCenter:
                workCenter.Update(request.Name, request.Description, request.CapacityPerHour, request.CostCenter);
                break;
            case Machine machine:
                machine.Update(
                    await CheckWorkstationAsync(machine.WorkCenterId, request.WorkstationId, cancellationToken),
                    request.Name,
                    request.Description,
                    request.MachineType,
                    request.Manufacturer,
                    request.Model,
                    request.SerialNumber,
                    request.CommissionedOn);
                break;
            case Warehouse warehouse:
                warehouse.Update(request.Name, request.Description, request.WarehouseType ?? warehouse.Type);
                break;
            case StorageLocation storageLocation:
                storageLocation.Update(
                    await CheckParentLocationAsync(
                        storageLocation.WarehouseId,
                        request.ParentLocationId,
                        storageLocation.Id,
                        cancellationToken),
                    request.Name,
                    request.Description,
                    request.StorageLocationType ?? storageLocation.Type,
                    request.IsBlocked ?? storageLocation.IsBlocked);
                break;
            default:
                unit.Rename(request.Name, request.Description);
                break;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(unit);
    }

    /// <summary>Plants and machines are counted by the licence: refuse to add or reactivate one beyond the licensed number.</summary>
    private Task EnsureLicenceAllowsAddingAsync(OrganizationLevel level, CancellationToken cancellationToken)
    {
        return level switch
        {
            OrganizationLevel.Plant => licenceLimitGate.EnsureCanAddAsync(MES.Application.Licensing.LicensedLimit.Plants, cancellationToken),
            OrganizationLevel.Machine => licenceLimitGate.EnsureCanAddAsync(MES.Application.Licensing.LicensedLimit.Machines, cancellationToken),
            _ => Task.CompletedTask,
        };
    }

    public async Task<OrganizationUnitDto> SetActiveAsync(
        OrganizationLevel level,
        Guid id,
        bool active,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Organization.Manage, cancellationToken);
        var unit = await FindAsync(level, id, cancellationToken, track: true);
        if (active)
        {
            if (!unit.IsActive)
            {
                await EnsureLicenceAllowsAddingAsync(level, cancellationToken);
            }
            if (OrganizationLevels.ParentOf(level) is { } parentLevelValue && unit.ParentId is { } productId)
            {
                var parent = await FindAsync(parentLevelValue, productId, cancellationToken);
                if (!parent.IsActive)
                {
                    throw new ConflictException(
                        $"Activate {OrganizationLevels.DisplayName(parentLevelValue)} {parent.Code} first.");
                }
            }
            unit.Activate();
        }
        else
        {
            var activeChild = await FirstChildAsync(level, id, activeOnly: true, cancellationToken);
            if (activeChild is not null)
            {
                throw new ConflictException(
                    $"{unit.Code} still has active {OrganizationLevels.DisplayName(activeChild.Level).ToLowerInvariant()} {activeChild.Code}. Deactivate its children first.");
            }
            unit.Deactivate();
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(unit);
    }

    public async Task DeleteAsync(OrganizationLevel level, Guid id, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Organization.Manage, cancellationToken);
        var unit = await FindAsync(level, id, cancellationToken, track: true);
        var child = await FirstChildAsync(level, id, activeOnly: false, cancellationToken);
        if (child is not null)
        {
            throw new ConflictException(
                $"{unit.Code} cannot be deleted because it contains {OrganizationLevels.DisplayName(child.Level).ToLowerInvariant()} {child.Code}.");
        }
        Remove(unit);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    // ---- helpers -------------------------------------------------------------------------------

    private IQueryable<OrganizationUnit> Units(OrganizationLevel level)
    {
        return level switch
        {
            OrganizationLevel.Company => dbContext.Companies,
            OrganizationLevel.BusinessUnit => dbContext.BusinessUnits,
            OrganizationLevel.Plant => dbContext.Plants,
            OrganizationLevel.Factory => dbContext.Factories,
            OrganizationLevel.Department => dbContext.Departments,
            OrganizationLevel.ProductionArea => dbContext.ProductionAreas,
            OrganizationLevel.ProductionLine => dbContext.ProductionLines,
            OrganizationLevel.WorkCenter => dbContext.WorkCenters,
            OrganizationLevel.Workstation => dbContext.Workstations,
            OrganizationLevel.Machine => dbContext.Machines,
            OrganizationLevel.Warehouse => dbContext.Warehouses,
            OrganizationLevel.StorageLocation => dbContext.StorageLocations,
            _ => throw new ArgumentOutOfRangeException(nameof(level)),
        };
    }

    private void Add(OrganizationUnit unit)
    {
        switch (unit)
        {
            case Company company: dbContext.Companies.Add(company);
            break;
            case BusinessUnit businessUnit: dbContext.BusinessUnits.Add(businessUnit);
            break;
            case Plant plant: dbContext.Plants.Add(plant);
            break;
            case Factory factory: dbContext.Factories.Add(factory);
            break;
            case Department department: dbContext.Departments.Add(department);
            break;
            case ProductionArea productionArea: dbContext.ProductionAreas.Add(productionArea);
            break;
            case ProductionLine productionLine: dbContext.ProductionLines.Add(productionLine);
            break;
            case WorkCenter workCenter: dbContext.WorkCenters.Add(workCenter);
            break;
            case Workstation workstation: dbContext.Workstations.Add(workstation);
            break;
            case Machine machine: dbContext.Machines.Add(machine);
            break;
            case Warehouse warehouse: dbContext.Warehouses.Add(warehouse);
            break;
            case StorageLocation storageLocation: dbContext.StorageLocations.Add(storageLocation);
            break;
        }
    }

    private void Remove(OrganizationUnit unit)
    {
        switch (unit)
        {
            case Company company: dbContext.Companies.Remove(company);
            break;
            case BusinessUnit businessUnit: dbContext.BusinessUnits.Remove(businessUnit);
            break;
            case Plant plant: dbContext.Plants.Remove(plant);
            break;
            case Factory factory: dbContext.Factories.Remove(factory);
            break;
            case Department department: dbContext.Departments.Remove(department);
            break;
            case ProductionArea productionArea: dbContext.ProductionAreas.Remove(productionArea);
            break;
            case ProductionLine productionLine: dbContext.ProductionLines.Remove(productionLine);
            break;
            case WorkCenter workCenter: dbContext.WorkCenters.Remove(workCenter);
            break;
            case Workstation workstation: dbContext.Workstations.Remove(workstation);
            break;
            case Machine machine: dbContext.Machines.Remove(machine);
            break;
            case Warehouse warehouse: dbContext.Warehouses.Remove(warehouse);
            break;
            case StorageLocation storageLocation: dbContext.StorageLocations.Remove(storageLocation);
            break;
        }
    }

    private async Task<OrganizationUnit> FindAsync(
        OrganizationLevel level,
        Guid id,
        CancellationToken cancellationToken,
        bool track = false)
    {
        var organizationUnitQuery = Units(level);
        if (!track)
        {
            organizationUnitQuery = organizationUnitQuery.AsNoTracking();
        }
        return await organizationUnitQuery.FirstOrDefaultAsync(
            organizationUnit => organizationUnit.Id == id,
            cancellationToken)
            ?? throw new NotFoundException(OrganizationLevels.DisplayName(level), id);
    }

    private static System.Linq.Expressions.Expression<Func<OrganizationUnit, bool>> ParentFilter(
        OrganizationLevel level,
        Guid parentId)
    {
        return level switch
        {
            OrganizationLevel.Company => organizationUnit => false,
            OrganizationLevel.BusinessUnit => organizationUnit =>
                ((BusinessUnit)organizationUnit).CompanyId == parentId,
            OrganizationLevel.Plant => organizationUnit => ((Plant)organizationUnit).CompanyId == parentId,
            OrganizationLevel.Factory => organizationUnit => ((Factory)organizationUnit).PlantId == parentId,
            OrganizationLevel.Department => organizationUnit => ((Department)organizationUnit).PlantId == parentId,
            OrganizationLevel.ProductionArea => organizationUnit =>
                ((ProductionArea)organizationUnit).FactoryId == parentId,
            OrganizationLevel.ProductionLine => organizationUnit =>
                ((ProductionLine)organizationUnit).ProductionAreaId == parentId,
            OrganizationLevel.WorkCenter => organizationUnit =>
                ((WorkCenter)organizationUnit).ProductionLineId == parentId,
            OrganizationLevel.Workstation => organizationUnit =>
                ((Workstation)organizationUnit).WorkCenterId == parentId,
            OrganizationLevel.Machine => organizationUnit => ((Machine)organizationUnit).WorkCenterId == parentId,
            OrganizationLevel.Warehouse => organizationUnit => ((Warehouse)organizationUnit).PlantId == parentId,
            OrganizationLevel.StorageLocation => organizationUnit =>
                ((StorageLocation)organizationUnit).WarehouseId == parentId,
            _ => throw new ArgumentOutOfRangeException(nameof(level)),
        };
    }

    private async Task<bool> CodeExistsAsync(
        OrganizationLevel level,
        Guid parentId,
        string code,
        Guid? excludeId,
        CancellationToken cancellationToken)
    {
        var organizationUnitQuery = Units(level)
            .AsNoTracking()
            .Where(organizationUnit => organizationUnit.Code == code);
        // Companies and machines are unique per tenant; everything else is unique within its parent.
        if (level is not (OrganizationLevel.Company or OrganizationLevel.Machine))
        {
            organizationUnitQuery = organizationUnitQuery.Where(ParentFilter(level, parentId));
        }
        if (excludeId is { } exceptionId)
        {
            organizationUnitQuery = organizationUnitQuery.Where(organizationUnit => organizationUnit.Id != exceptionId);
        }
        return await organizationUnitQuery.AnyAsync(cancellationToken);
    }

    private async Task<OrganizationUnit?> FirstChildAsync(
        OrganizationLevel level,
        Guid id,
        bool activeOnly,
        CancellationToken cancellationToken)
    {
        foreach (var childLevel in OrganizationLevels.ChildrenOf(level))
        {
            var organizationUnitQuery = Units(childLevel).AsNoTracking().Where(ParentFilter(childLevel, id));
            if (activeOnly)
            {
                organizationUnitQuery = organizationUnitQuery.Where(organizationUnit => organizationUnit.IsActive);
            }
            var child = await organizationUnitQuery
                .OrderBy(organizationUnit => organizationUnit.Code)
                .FirstOrDefaultAsync(cancellationToken);
            if (child is not null)
            {
                return child;
            }
        }
        // Plants may also reference a business unit; that link blocks deactivation/deletion too.
        if (level == OrganizationLevel.BusinessUnit)
        {
            var plantQuery = dbContext.Plants.AsNoTracking().Where(existingPlant => existingPlant.BusinessUnitId == id);
            if (activeOnly)
            {
                plantQuery = plantQuery.Where(existingPlant => existingPlant.IsActive);
            }
            var plant = await plantQuery.FirstOrDefaultAsync(cancellationToken);
            if (plant is not null)
            {
                return plant;
            }
        }
        return null;
    }

    private async Task<Plant> NewPlantAsync(
        Guid companyId,
        OrganizationUnitRequest organizationUnitRequest,
        CancellationToken cancellationToken)
    {
        await CheckBusinessUnitAsync(companyId, organizationUnitRequest.BusinessUnitId, cancellationToken);
        var company = await dbContext.Companies
            .AsNoTracking()
            .FirstAsync(existingCompany => existingCompany.Id == companyId, cancellationToken);
        return new Plant(
            companyId,
            organizationUnitRequest.BusinessUnitId,
            organizationUnitRequest.Code,
            organizationUnitRequest.Name,
            organizationUnitRequest.Description,
            organizationUnitRequest.TimeZoneId ?? company.TimeZoneId,
            organizationUnitRequest.CurrencyCode,
            organizationUnitRequest.Address,
            organizationUnitRequest.City,
            organizationUnitRequest.CountryCode ?? company.CountryCode,
            organizationUnitRequest.Industry ?? IndustryType.General);
    }

    private async Task CheckBusinessUnitAsync(Guid companyId, Guid? businessUnitId, CancellationToken cancellationToken)
    {
        if (businessUnitId is null)
        {
            return;
        }
        var belongsToCompany = await dbContext.BusinessUnits.AnyAsync(
            businessUnit => businessUnit.Id == businessUnitId && businessUnit.CompanyId == companyId,
            cancellationToken);
        if (!belongsToCompany)
        {
            throw new ValidationFailedException(
                nameof(OrganizationUnitRequest.BusinessUnitId),
                "The business unit must belong to the same company.");
        }
    }

    private async Task<Guid?> CheckWorkstationAsync(
        Guid workCenterId,
        Guid? workstationId,
        CancellationToken cancellationToken)
    {
        if (workstationId is null)
        {
            return null;
        }
        var belongsToWorkCenter = await dbContext.Workstations.AnyAsync(
            workstation => workstation.Id == workstationId && workstation.WorkCenterId == workCenterId,
            cancellationToken);
        if (!belongsToWorkCenter)
        {
            throw new ValidationFailedException(
                nameof(OrganizationUnitRequest.WorkstationId),
                "The workstation must belong to the machine's work center.");
        }
        return workstationId;
    }

    private async Task<Guid?> CheckParentLocationAsync(
        Guid warehouseId,
        Guid? parentLocationId,
        Guid? selfId,
        CancellationToken cancellationToken)
    {
        if (parentLocationId is null)
        {
            return null;
        }
        if (parentLocationId == selfId)
        {
            throw new DomainException("A storage location cannot be its own parent.");
        }
        var locations = await dbContext.StorageLocations
            .AsNoTracking()
            .Where(storageLocation => storageLocation.WarehouseId == warehouseId)
            .Select(storageLocation => new { storageLocation.Id, storageLocation.ParentLocationId })
            .ToListAsync(cancellationToken);
        if (locations.All(location => location.Id != parentLocationId))
        {
            throw new ValidationFailedException(
                nameof(OrganizationUnitRequest.ParentLocationId),
                "The parent location must be in the same warehouse.");
        }
        if (selfId is { } self)
        {
            // Walk up from the proposed parent; reaching ourselves would create a cycle.
            var parents = locations.ToDictionary(location => location.Id, location => location.ParentLocationId);
            for (Guid? cursor = parentLocationId; cursor is { } cursorId; cursor = parents.GetValueOrDefault(cursorId))
            {
                if (cursorId == self)
                {
                    throw new DomainException("That parent would create a cycle of storage locations.");
                }
            }
        }
        return parentLocationId;
    }

    internal static OrganizationUnitDto ToDto(OrganizationUnit organizationUnit)
    {
        var unitDto = new OrganizationUnitDto
        {
            Id = organizationUnit.Id,
            Level = organizationUnit.Level,
            ParentId = organizationUnit.ParentId,
            Code = organizationUnit.Code,
            Name = organizationUnit.Name,
            Description = organizationUnit.Description,
            IsActive = organizationUnit.IsActive,
            Version = organizationUnit.Version,
        };
        return organizationUnit switch
        {
            Company company => unitDto with
            {
                LegalName = company.LegalName,
                CountryCode = company.CountryCode,
                CurrencyCode = company.CurrencyCode,
                TimeZoneId = company.TimeZoneId,
                DefaultCulture = company.DefaultCulture
            },
            Plant plant => unitDto with
            {
                BusinessUnitId = plant.BusinessUnitId,
                TimeZoneId = plant.TimeZoneId,
                CurrencyCode = plant.CurrencyCode,
                Address = plant.Address,
                City = plant.City,
                CountryCode = plant.CountryCode,
                Industry = plant.Industry
            },
            Department department => unitDto with { CostCenter = department.CostCenter },
            ProductionLine productionLine => unitDto with
            {
                Mode = productionLine.Mode,
                TaktTimeSeconds = productionLine.TaktTimeSeconds
            },
            WorkCenter workCenter => unitDto with
            {
                CapacityPerHour = workCenter.CapacityPerHour,
                CostCenter = workCenter.CostCenter
            },
            Machine machine => unitDto with
            {
                WorkstationId = machine.WorkstationId,
                MachineType = machine.MachineType,
                Manufacturer = machine.Manufacturer,
                Model = machine.Model,
                SerialNumber = machine.SerialNumber,
                CommissionedOn = machine.CommissionedOn
            },
            Warehouse warehouse => unitDto with { WarehouseType = warehouse.Type },
            StorageLocation storageLocation => unitDto with
            {
                ParentLocationId = storageLocation.ParentLocationId,
                StorageLocationType = storageLocation.Type,
                IsBlocked = storageLocation.IsBlocked
            },
            _ => unitDto,
        };
    }
}
