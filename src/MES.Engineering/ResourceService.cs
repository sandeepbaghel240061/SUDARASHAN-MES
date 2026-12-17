using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Engineering;
using MES.Shared.Paging;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Engineering;

public interface IResourceService
{
    Task<PagedResult<EquipmentDto>> ListEquipmentAsync(
        PageRequest page,
        Guid? plantId = null,
        CancellationToken cancellationToken = default);

    Task<EquipmentDto> GetEquipmentAsync(Guid id, CancellationToken cancellationToken = default);

    Task<EquipmentDto> SaveEquipmentAsync(
        Guid? id,
        EquipmentRequest request,
        CancellationToken cancellationToken = default);

    Task<EquipmentDto> SetEquipmentStatusAsync(
        Guid id,
        EquipmentStatus status,
        CancellationToken cancellationToken = default);

    Task<PagedResult<ResourceDto>> ListResourcesAsync(
        PageRequest page,
        Guid? plantId = null,
        CancellationToken cancellationToken = default);

    Task<ResourceDto> SaveResourceAsync(
        Guid? id,
        ResourceRequest request,
        CancellationToken cancellationToken = default);

    Task<ResourceDto> SetResourceActiveAsync(Guid id, bool active, CancellationToken cancellationToken = default);

    /// <summary>Lookups for engineering forms: plants, lines, work centers, machines, resources, tools, operation masters.</summary>
    Task<IReadOnlyList<LookupDto>> LookupAsync(
        string kind,
        Guid? parentId = null,
        CancellationToken cancellationToken = default);
}

/// <summary>Equipment (asset hierarchy) and resource (capacity) masters.</summary>
internal sealed class ResourceService(IApplicationDbContext dbContext, IAccessGuard guard) : IResourceService
{
    public async Task<PagedResult<EquipmentDto>> ListEquipmentAsync(
        PageRequest page,
        Guid? plantId = null,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, cancellationToken);
        var equipmentQuery = dbContext.Equipment
            .AsNoTracking()
            .Include(equipment => equipment.Properties)
            .AsQueryable();
        if (plantId is { } plantIdValue)
        {
            equipmentQuery = equipmentQuery.Where(equipment => equipment.PlantId == plantIdValue);
        }
        if (!page.IncludeInactive)
        {
            equipmentQuery = equipmentQuery.Where(equipment => equipment.Status != EquipmentStatus.Retired);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            equipmentQuery = equipmentQuery.Where(equipment => EF.Functions.Like(equipment.Code, pattern, "\\")
                || EF.Functions.Like(equipment.Name.ToUpper(), pattern, "\\")
                || (equipment.SerialNumber != null
                    && EF.Functions.Like(equipment.SerialNumber.ToUpper(), pattern, "\\")));
        }
        var total = await equipmentQuery.CountAsync(cancellationToken);
        var rows = await equipmentQuery
            .OrderBy(equipment => equipment.Code)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .ToListAsync(cancellationToken);
        var maps = await NamesAsync(rows, cancellationToken);
        return new PagedResult<EquipmentDto>(
            rows.Select(equipment => Map(equipment, maps)).ToList(),
            total,
            page.SafePage,
            page.SafePageSize);
    }

    public async Task<EquipmentDto> GetEquipmentAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, cancellationToken);
        var equipment = await dbContext.Equipment
            .AsNoTracking()
            .Include(existingEquipment => existingEquipment.Properties)
            .FirstOrDefaultAsync(existingEquipment => existingEquipment.Id == id, cancellationToken)
            ?? throw new NotFoundException("Equipment", id);
        return Map(equipment, await NamesAsync([equipment], cancellationToken));
    }

    public async Task<EquipmentDto> SaveEquipmentAsync(
        Guid? id,
        EquipmentRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, cancellationToken);
        if (!await dbContext.Plants.AnyAsync(plant => plant.Id == request.PlantId, cancellationToken))
        {
            throw new ValidationFailedException(nameof(request.PlantId), "Plant not found.");
        }
        if (request.WorkCenterId is { } workCenterId
            && !await WorkCenterInPlantAsync(workCenterId, request.PlantId, cancellationToken))
        {
            throw new ValidationFailedException(
                nameof(request.WorkCenterId),
                "The work center is not in the selected plant.");
        }
        if (request.MachineId is { } machineId
            && !await dbContext.Machines.AnyAsync(
                machine => machine.Id == machineId
                    && (request.WorkCenterId == null || machine.WorkCenterId == request.WorkCenterId),
                cancellationToken))
        {
            throw new ValidationFailedException(
                nameof(request.MachineId),
                "Machine not found in the selected work center.");
        }

        Equipment equipment;
        if (id is null)
        {
            equipment = new Equipment(request.Code, request.Name, request.Class, request.PlantId);
            if (await dbContext.Equipment.AnyAsync(
                existingEquipment => existingEquipment.Code == equipment.Code,
                cancellationToken))
            {
                throw new ConflictException($"Equipment {equipment.Code} already exists.");
            }
            dbContext.Equipment.Add(equipment);
        }
        else
        {
            equipment = await dbContext.Equipment
                .Include(existingEquipment => existingEquipment.Properties)
                .FirstOrDefaultAsync(existingEquipment => existingEquipment.Id == id, cancellationToken)
                ?? throw new NotFoundException("Equipment", id);
            if (request.Version is { } version)
            {
                dbContext.ExpectVersion(equipment, version);
            }
            if (equipment.PlantId != request.PlantId)
            {
                throw new ValidationFailedException(
                    nameof(request.PlantId),
                    "Equipment cannot move between plants; retire it and create a new record.");
            }
        }
        equipment.Update(
            request.Name,
            request.Description,
            request.Class,
            request.WorkCenterId,
            request.MachineId,
            request.Manufacturer,
            request.Model,
            request.SerialNumber,
            request.AssetNumber,
            request.CommissionedOn);

        if (request.ParentEquipmentId is { } parentId)
        {
            var parent = await dbContext.Equipment
                .AsNoTracking()
                .FirstOrDefaultAsync(existingEquipment => existingEquipment.Id == parentId, cancellationToken)
                ?? throw new ValidationFailedException(
                    nameof(request.ParentEquipmentId),
                    "Parent equipment not found.");
            if (parent.PlantId != request.PlantId)
            {
                throw new ValidationFailedException(
                    nameof(request.ParentEquipmentId),
                    "The parent equipment is in another plant.");
            }
            equipment.SetParent(parentId, await AncestorsAsync(parentId, cancellationToken));
        }
        else
        {
            equipment.SetParent(null, []);
        }

        if (request.Properties is not null)
        {
            foreach (var equipmentProperty in equipment.Properties
                .Where(equipmentProperty => request.Properties.All(equipmentPropertyDto => !string.Equals(
                    equipmentPropertyDto.Name,
                    equipmentProperty.Name,
                    StringComparison.OrdinalIgnoreCase)))
                .ToList())
            {
                equipment.RemoveProperty(equipmentProperty.Name);
            }
            foreach (var equipmentPropertyDto in request.Properties)
            {
                equipment.SetProperty(equipmentPropertyDto.Name, equipmentPropertyDto.Value, equipmentPropertyDto.Unit);
            }
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(equipment, await NamesAsync([equipment], cancellationToken));
    }

    public async Task<EquipmentDto> SetEquipmentStatusAsync(
        Guid id,
        EquipmentStatus status,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, cancellationToken);
        var equipment = await dbContext.Equipment
            .Include(existingEquipment => existingEquipment.Properties)
            .FirstOrDefaultAsync(existingEquipment => existingEquipment.Id == id, cancellationToken)
            ?? throw new NotFoundException("Equipment", id);
        if (status == EquipmentStatus.Retired
            && await dbContext.Equipment.AnyAsync(
                existingEquipment => existingEquipment.ParentEquipmentId == id
                    && existingEquipment.Status != EquipmentStatus.Retired,
                cancellationToken))
        {
            throw new ConflictException("Retire or move the child equipment first.");
        }
        equipment.ChangeStatus(status);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(equipment, await NamesAsync([equipment], cancellationToken));
    }

    public async Task<PagedResult<ResourceDto>> ListResourcesAsync(
        PageRequest page,
        Guid? plantId = null,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, cancellationToken);
        var manufacturingResourceQuery = dbContext.Resources.AsNoTracking();
        if (plantId is { } plantIdValue)
        {
            manufacturingResourceQuery = manufacturingResourceQuery.Where(
                manufacturingResource => manufacturingResource.PlantId == plantIdValue);
        }
        if (!page.IncludeInactive)
        {
            manufacturingResourceQuery = manufacturingResourceQuery.Where(
                manufacturingResource => manufacturingResource.IsActive);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            manufacturingResourceQuery = manufacturingResourceQuery.Where(manufacturingResource => EF.Functions.Like(
                manufacturingResource.Code,
                pattern,
                "\\")
                || EF.Functions.Like(manufacturingResource.Name.ToUpper(), pattern, "\\"));
        }
        var total = await manufacturingResourceQuery.CountAsync(cancellationToken);
        var rows = await manufacturingResourceQuery
            .OrderBy(manufacturingResource => manufacturingResource.Code)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .ToListAsync(cancellationToken);
        var maps = await ResourceNamesAsync(rows, cancellationToken);
        return new PagedResult<ResourceDto>(
            rows.Select(manufacturingResource => Map(manufacturingResource, maps)).ToList(),
            total,
            page.SafePage,
            page.SafePageSize);
    }

    public async Task<ResourceDto> SaveResourceAsync(
        Guid? id,
        ResourceRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, cancellationToken);
        if (!await dbContext.Plants.AnyAsync(plant => plant.Id == request.PlantId, cancellationToken))
        {
            throw new ValidationFailedException(nameof(request.PlantId), "Plant not found.");
        }
        if (request.WorkCenterId is { } workCenterId
            && !await WorkCenterInPlantAsync(workCenterId, request.PlantId, cancellationToken))
        {
            throw new ValidationFailedException(
                nameof(request.WorkCenterId),
                "The work center is not in the selected plant.");
        }
        if (request.EquipmentId is { } equipmentId
            && !await dbContext.Equipment.AnyAsync(
                equipment => equipment.Id == equipmentId && equipment.PlantId == request.PlantId,
                cancellationToken))
        {
            throw new ValidationFailedException(
                nameof(request.EquipmentId),
                "Equipment not found in the selected plant.");
        }
        ManufacturingResource result;
        if (id is null)
        {
            result = new ManufacturingResource(request.Code, request.Name, request.Type, request.PlantId);
            if (await dbContext.Resources.AnyAsync(
                manufacturingResource => manufacturingResource.Code == result.Code,
                cancellationToken))
            {
                throw new ConflictException($"Resource {result.Code} already exists.");
            }
            dbContext.Resources.Add(result);
        }
        else
        {
            result = await dbContext.Resources.FirstOrDefaultAsync(
                manufacturingResource => manufacturingResource.Id == id,
                cancellationToken)
                ?? throw new NotFoundException("Resource", id);
            if (request.Version is { } version)
            {
                dbContext.ExpectVersion(result, version);
            }
            if (result.PlantId != request.PlantId)
            {
                throw new ValidationFailedException(nameof(request.PlantId), "A resource cannot move between plants.");
            }
        }
        result.Update(
            request.Name,
            request.Description,
            request.Type,
            request.WorkCenterId,
            request.EquipmentId,
            request.Units,
            request.HoursPerDay,
            request.EfficiencyPercent,
            request.CostRatePerHour,
            request.CurrencyCode);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(result, await ResourceNamesAsync([result], cancellationToken));
    }

    public async Task<ResourceDto> SetResourceActiveAsync(
        Guid id,
        bool active,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, cancellationToken);
        var result = await dbContext.Resources.FirstOrDefaultAsync(
            manufacturingResource => manufacturingResource.Id == id,
            cancellationToken)
            ?? throw new NotFoundException("Resource", id);
        if (active)
        {
            result.Activate();
        }
        else
        {
            result.Deactivate();
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(result, await ResourceNamesAsync([result], cancellationToken));
    }

    public async Task<IReadOnlyList<LookupDto>> LookupAsync(
        string kind,
        Guid? parentId = null,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, cancellationToken);
        IQueryable<LookupRow> lookupRowQuery = kind.ToLowerInvariant() switch
        {
            "plants" => dbContext.Plants
                .Where(plant => plant.IsActive)
                .Select(plant => new LookupRow { Id = plant.Id, Code = plant.Code, Name = plant.Name }),
            "lines" => from productionLine in dbContext.ProductionLines
                       join productionArea in dbContext.ProductionAreas on productionLine.ProductionAreaId equals productionArea.Id
                       join factory in dbContext.Factories on productionArea.FactoryId equals factory.Id
                       where productionLine.IsActive && (parentId == null || factory.PlantId == parentId)
                       select new LookupRow
                       {
                           Id = productionLine.Id,
                           Code = productionLine.Code,
                           Name = productionLine.Name
                       },
            "workcenters" => dbContext.WorkCenters
                .Where(workCenter => workCenter.IsActive
                    && (parentId == null || workCenter.ProductionLineId == parentId))
                .Select(workCenter => new LookupRow
                {
                    Id = workCenter.Id,
                    Code = workCenter.Code,
                    Name = workCenter.Name
                }),
            "machines" => dbContext.Machines
                .Where(machine => machine.IsActive && (parentId == null || machine.WorkCenterId == parentId))
                .Select(machine => new LookupRow { Id = machine.Id, Code = machine.Code, Name = machine.Name }),
            "resources" => dbContext.Resources
                .Where(manufacturingResource => manufacturingResource.IsActive
                    && (parentId == null || manufacturingResource.PlantId == parentId))
                .Select(manufacturingResource => new LookupRow
                {
                    Id = manufacturingResource.Id,
                    Code = manufacturingResource.Code,
                    Name = manufacturingResource.Name
                }),
            "equipment" => dbContext.Equipment
                .Where(equipment => equipment.Status != EquipmentStatus.Retired
                    && (parentId == null || equipment.PlantId == parentId))
                .Select(equipment => new LookupRow { Id = equipment.Id, Code = equipment.Code, Name = equipment.Name }),
            "tools" => dbContext.Tools
                .Where(tool => tool.Status != Domain.MasterData.ToolStatus.Retired)
                .Select(tool => new LookupRow { Id = tool.Id, Code = tool.Code, Name = tool.Name }),
            "operations" => dbContext.Operations
                .Where(operationDefinition => operationDefinition.IsActive)
                .Select(operationDefinition => new LookupRow
                {
                    Id = operationDefinition.Id,
                    Code = operationDefinition.Code,
                    Name = operationDefinition.Name
                }),
            "products" => dbContext.Products
                .Where(product => product.IsActive)
                .Select(product => new LookupRow { Id = product.Id, Code = product.Code, Name = product.Name }),
            "variants" => dbContext.Products
                .Where(product => product.Id == parentId)
                .SelectMany(product => product.Variants)
                .Select(productVariant => new LookupRow
                {
                    Id = productVariant.Id,
                    Code = productVariant.Code,
                    Name = productVariant.Name
                }),
            "units" => dbContext.UnitsOfMeasure
                .Where(unitOfMeasure => unitOfMeasure.IsActive)
                .Select(unitOfMeasure => new LookupRow
                {
                    Id = unitOfMeasure.Id,
                    Code = unitOfMeasure.Code,
                    Name = unitOfMeasure.Name
                }),
            _ => throw new ValidationFailedException(nameof(kind), $"Unknown lookup '{kind}'."),
        };
        return await lookupRowQuery
            .OrderBy(lookupRow => lookupRow.Code)
            .Take(1000)
            .Select(lookupRow => new LookupDto(lookupRow.Id, lookupRow.Code, lookupRow.Name))
            .ToListAsync(cancellationToken);
    }

    /// <summary>Projection target that EF can order by (a positional record constructor cannot be translated in ORDER BY).</summary>
    private sealed class LookupRow
    {
        public Guid Id { get; init; }
        public string Code { get; init; } = "";
        public string Name { get; init; } = "";
    }

    // ---- helpers ----------------------------------------------------------------------------------

    private async Task<bool> WorkCenterInPlantAsync(
        Guid workCenterId,
        Guid plantId,
        CancellationToken cancellationToken)
    {
        return await (from workCenter in dbContext.WorkCenters
                      join productionLine in dbContext.ProductionLines on workCenter.ProductionLineId equals productionLine.Id
                      join productionArea in dbContext.ProductionAreas on productionLine.ProductionAreaId equals productionArea.Id
                      join factory in dbContext.Factories on productionArea.FactoryId equals factory.Id
                      where workCenter.Id == workCenterId && factory.PlantId == plantId
                      select workCenter.Id).AnyAsync(cancellationToken);
    }

    private async Task<List<Guid>> AncestorsAsync(Guid id, CancellationToken cancellationToken)
    {
        var chain = new List<Guid> { id };
        Guid? current = id;
        for (var index = 0; index < 50 && current is not null; index++)
        {
            current = await dbContext.Equipment
                .AsNoTracking()
                .Where(equipment => equipment.Id == current)
                .Select(equipment => equipment.ParentEquipmentId)
                .FirstOrDefaultAsync(cancellationToken);
            if (current is { } currentId) { if (chain.Contains(currentId))
            {
                break;
            }
            chain.Add(currentId); }
        }
        return chain;
    }

    private sealed record Names(
        Dictionary<Guid, string> Plants,
        Dictionary<Guid, string> WorkCenters,
        Dictionary<Guid, string> Machines,
        Dictionary<Guid, string> Equipment);

    private async Task<Names> NamesAsync(IReadOnlyCollection<Equipment> rows, CancellationToken cancellationToken)
    {
        var plantIds = rows.Select(equipment => equipment.PlantId).Distinct().ToList();
        var workCenterIds = rows
            .Where(equipment => equipment.WorkCenterId != null)
            .Select(equipment => equipment.WorkCenterId!.Value)
            .Distinct()
            .ToList();
        var machineIds = rows
            .Where(equipment => equipment.MachineId != null)
            .Select(equipment => equipment.MachineId!.Value)
            .Distinct()
            .ToList();
        var equipmentIds = rows
            .Where(equipment => equipment.ParentEquipmentId != null)
            .Select(equipment => equipment.ParentEquipmentId!.Value)
            .Distinct()
            .ToList();
        return new Names(
            await dbContext.Plants
                .AsNoTracking()
                .Where(plant => plantIds.Contains(plant.Id))
                .ToDictionaryAsync(plant => plant.Id, plant => plant.Code, cancellationToken),
            await dbContext.WorkCenters
                .AsNoTracking()
                .Where(workCenter => workCenterIds.Contains(workCenter.Id))
                .ToDictionaryAsync(workCenter => workCenter.Id, workCenter => workCenter.Code, cancellationToken),
            await dbContext.Machines
                .AsNoTracking()
                .Where(machine => machineIds.Contains(machine.Id))
                .ToDictionaryAsync(machine => machine.Id, machine => machine.Code, cancellationToken),
            await dbContext.Equipment
                .AsNoTracking()
                .Where(equipment => equipmentIds.Contains(equipment.Id))
                .ToDictionaryAsync(equipment => equipment.Id, equipment => equipment.Code, cancellationToken));
    }

    private async Task<Names> ResourceNamesAsync(
        IReadOnlyCollection<ManufacturingResource> rows,
        CancellationToken cancellationToken)
    {
        var plantIds = rows.Select(manufacturingResource => manufacturingResource.PlantId).Distinct().ToList();
        var workCenterIds = rows
            .Where(manufacturingResource => manufacturingResource.WorkCenterId != null)
            .Select(manufacturingResource => manufacturingResource.WorkCenterId!.Value)
            .Distinct()
            .ToList();
        var equipmentIds = rows
            .Where(manufacturingResource => manufacturingResource.EquipmentId != null)
            .Select(manufacturingResource => manufacturingResource.EquipmentId!.Value)
            .Distinct()
            .ToList();
        return new Names(
            await dbContext.Plants
                .AsNoTracking()
                .Where(plant => plantIds.Contains(plant.Id))
                .ToDictionaryAsync(plant => plant.Id, plant => plant.Code, cancellationToken),
            await dbContext.WorkCenters
                .AsNoTracking()
                .Where(workCenter => workCenterIds.Contains(workCenter.Id))
                .ToDictionaryAsync(workCenter => workCenter.Id, workCenter => workCenter.Code, cancellationToken),
            [],
            await dbContext.Equipment
                .AsNoTracking()
                .Where(equipment => equipmentIds.Contains(equipment.Id))
                .ToDictionaryAsync(equipment => equipment.Id, equipment => equipment.Code, cancellationToken));
    }

    private static EquipmentDto Map(Equipment equipment, Names names)
    {
        return new(
            equipment.Id,
            equipment.Code,
            equipment.Name,
            equipment.Description,
            equipment.Class,
            equipment.PlantId,
            names.Plants.GetValueOrDefault(equipment.PlantId),
            equipment.ParentEquipmentId,
            equipment.ParentEquipmentId is { } parentEquipmentId
                ? names.Equipment.GetValueOrDefault(parentEquipmentId)
                : null,
            equipment.WorkCenterId,
            equipment.WorkCenterId is { } workCenterId ? names.WorkCenters.GetValueOrDefault(workCenterId) : null,
            equipment.MachineId,
            equipment.MachineId is { } machineId ? names.Machines.GetValueOrDefault(machineId) : null,
            equipment.Manufacturer,
            equipment.Model,
            equipment.SerialNumber,
            equipment.AssetNumber,
            equipment.CommissionedOn,
            equipment.Status,
            equipment.Properties
                .OrderBy(equipmentProperty => equipmentProperty.Name)
                .Select(equipmentProperty => new EquipmentPropertyDto(
                    equipmentProperty.Name,
                    equipmentProperty.Value,
                    equipmentProperty.Unit))
                .ToList(),
            equipment.Version);
    }

    private static ResourceDto Map(ManufacturingResource manufacturingResource, Names names)
    {
        return new(
            manufacturingResource.Id,
            manufacturingResource.Code,
            manufacturingResource.Name,
            manufacturingResource.Description,
            manufacturingResource.Type,
            manufacturingResource.PlantId,
            names.Plants.GetValueOrDefault(manufacturingResource.PlantId),
            manufacturingResource.WorkCenterId,
            manufacturingResource.WorkCenterId is { } workCenterId
                ? names.WorkCenters.GetValueOrDefault(workCenterId)
                : null,
            manufacturingResource.EquipmentId,
            manufacturingResource.EquipmentId is { } equipmentId
                ? names.Equipment.GetValueOrDefault(equipmentId)
                : null,
            manufacturingResource.Units,
            manufacturingResource.HoursPerDay,
            manufacturingResource.EfficiencyPercent,
            manufacturingResource.CapacityHoursPerDay,
            manufacturingResource.CostRatePerHour,
            manufacturingResource.CurrencyCode,
            manufacturingResource.IsActive,
            manufacturingResource.Version);
    }
}
