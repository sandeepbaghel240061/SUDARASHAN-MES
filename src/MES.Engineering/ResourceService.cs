using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Engineering;
using MES.Shared.Paging;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Engineering;

public interface IResourceService
{
    Task<PagedResult<EquipmentDto>> ListEquipmentAsync(PageRequest page, Guid? plantId = null, CancellationToken ct = default);
    Task<EquipmentDto> GetEquipmentAsync(Guid id, CancellationToken ct = default);
    Task<EquipmentDto> SaveEquipmentAsync(Guid? id, EquipmentRequest request, CancellationToken ct = default);
    Task<EquipmentDto> SetEquipmentStatusAsync(Guid id, EquipmentStatus status, CancellationToken ct = default);

    Task<PagedResult<ResourceDto>> ListResourcesAsync(PageRequest page, Guid? plantId = null, CancellationToken ct = default);
    Task<ResourceDto> SaveResourceAsync(Guid? id, ResourceRequest request, CancellationToken ct = default);
    Task<ResourceDto> SetResourceActiveAsync(Guid id, bool active, CancellationToken ct = default);

    /// <summary>Lookups for engineering forms: plants, lines, work centers, machines, resources, tools, operation masters.</summary>
    Task<IReadOnlyList<LookupDto>> LookupAsync(string kind, Guid? parentId = null, CancellationToken ct = default);
}

/// <summary>Equipment (asset hierarchy) and resource (capacity) masters.</summary>
internal sealed class ResourceService(IApplicationDbContext db, IAccessGuard guard) : IResourceService
{
    public async Task<PagedResult<EquipmentDto>> ListEquipmentAsync(PageRequest page, Guid? plantId = null, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, ct);
        var q = db.Equipment.AsNoTracking().Include(e => e.Properties).AsQueryable();
        if (plantId is { } p) q = q.Where(e => e.PlantId == p);
        if (!page.IncludeInactive) q = q.Where(e => e.Status != EquipmentStatus.Retired);
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            q = q.Where(e => EF.Functions.Like(e.Code, pattern, "\\") || EF.Functions.Like(e.Name.ToUpper(), pattern, "\\")
                             || (e.SerialNumber != null && EF.Functions.Like(e.SerialNumber.ToUpper(), pattern, "\\")));
        }
        var total = await q.CountAsync(ct);
        var rows = await q.OrderBy(e => e.Code).Skip(page.Skip).Take(page.SafePageSize).ToListAsync(ct);
        var maps = await NamesAsync(rows, ct);
        return new PagedResult<EquipmentDto>(rows.Select(e => Map(e, maps)).ToList(), total, page.SafePage, page.SafePageSize);
    }

    public async Task<EquipmentDto> GetEquipmentAsync(Guid id, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, ct);
        var e = await db.Equipment.AsNoTracking().Include(x => x.Properties).FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Equipment", id);
        return Map(e, await NamesAsync([e], ct));
    }

    public async Task<EquipmentDto> SaveEquipmentAsync(Guid? id, EquipmentRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, ct);
        if (!await db.Plants.AnyAsync(p => p.Id == r.PlantId, ct)) throw new ValidationFailedException(nameof(r.PlantId), "Plant not found.");
        if (r.WorkCenterId is { } wc && !await WorkCenterInPlantAsync(wc, r.PlantId, ct)) throw new ValidationFailedException(nameof(r.WorkCenterId), "The work center is not in the selected plant.");
        if (r.MachineId is { } m && !await db.Machines.AnyAsync(x => x.Id == m && (r.WorkCenterId == null || x.WorkCenterId == r.WorkCenterId), ct))
            throw new ValidationFailedException(nameof(r.MachineId), "Machine not found in the selected work center.");

        Equipment e;
        if (id is null)
        {
            e = new Equipment(r.Code, r.Name, r.Class, r.PlantId);
            if (await db.Equipment.AnyAsync(x => x.Code == e.Code, ct)) throw new ConflictException($"Equipment {e.Code} already exists.");
            db.Equipment.Add(e);
        }
        else
        {
            e = await db.Equipment.Include(x => x.Properties).FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Equipment", id);
            if (r.Version is { } v) db.ExpectVersion(e, v);
            if (e.PlantId != r.PlantId) throw new ValidationFailedException(nameof(r.PlantId), "Equipment cannot move between plants; retire it and create a new record.");
        }
        e.Update(r.Name, r.Description, r.Class, r.WorkCenterId, r.MachineId, r.Manufacturer, r.Model, r.SerialNumber, r.AssetNumber, r.CommissionedOn);

        if (r.ParentEquipmentId is { } parentId)
        {
            var parent = await db.Equipment.AsNoTracking().FirstOrDefaultAsync(x => x.Id == parentId, ct) ?? throw new ValidationFailedException(nameof(r.ParentEquipmentId), "Parent equipment not found.");
            if (parent.PlantId != r.PlantId) throw new ValidationFailedException(nameof(r.ParentEquipmentId), "The parent equipment is in another plant.");
            e.SetParent(parentId, await AncestorsAsync(parentId, ct));
        }
        else e.SetParent(null, []);

        if (r.Properties is not null)
        {
            foreach (var p in e.Properties.Where(p => r.Properties.All(n => !string.Equals(n.Name, p.Name, StringComparison.OrdinalIgnoreCase))).ToList()) e.RemoveProperty(p.Name);
            foreach (var p in r.Properties) e.SetProperty(p.Name, p.Value, p.Unit);
        }
        await db.SaveChangesAsync(ct);
        return Map(e, await NamesAsync([e], ct));
    }

    public async Task<EquipmentDto> SetEquipmentStatusAsync(Guid id, EquipmentStatus status, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, ct);
        var e = await db.Equipment.Include(x => x.Properties).FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Equipment", id);
        if (status == EquipmentStatus.Retired && await db.Equipment.AnyAsync(x => x.ParentEquipmentId == id && x.Status != EquipmentStatus.Retired, ct))
            throw new ConflictException("Retire or move the child equipment first.");
        e.ChangeStatus(status);
        await db.SaveChangesAsync(ct);
        return Map(e, await NamesAsync([e], ct));
    }

    public async Task<PagedResult<ResourceDto>> ListResourcesAsync(PageRequest page, Guid? plantId = null, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, ct);
        var q = db.Resources.AsNoTracking();
        if (plantId is { } p) q = q.Where(r => r.PlantId == p);
        if (!page.IncludeInactive) q = q.Where(r => r.IsActive);
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            q = q.Where(r => EF.Functions.Like(r.Code, pattern, "\\") || EF.Functions.Like(r.Name.ToUpper(), pattern, "\\"));
        }
        var total = await q.CountAsync(ct);
        var rows = await q.OrderBy(r => r.Code).Skip(page.Skip).Take(page.SafePageSize).ToListAsync(ct);
        var maps = await ResourceNamesAsync(rows, ct);
        return new PagedResult<ResourceDto>(rows.Select(r => Map(r, maps)).ToList(), total, page.SafePage, page.SafePageSize);
    }

    public async Task<ResourceDto> SaveResourceAsync(Guid? id, ResourceRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, ct);
        if (!await db.Plants.AnyAsync(p => p.Id == r.PlantId, ct)) throw new ValidationFailedException(nameof(r.PlantId), "Plant not found.");
        if (r.WorkCenterId is { } wc && !await WorkCenterInPlantAsync(wc, r.PlantId, ct)) throw new ValidationFailedException(nameof(r.WorkCenterId), "The work center is not in the selected plant.");
        if (r.EquipmentId is { } eq && !await db.Equipment.AnyAsync(x => x.Id == eq && x.PlantId == r.PlantId, ct)) throw new ValidationFailedException(nameof(r.EquipmentId), "Equipment not found in the selected plant.");
        ManufacturingResource res;
        if (id is null)
        {
            res = new ManufacturingResource(r.Code, r.Name, r.Type, r.PlantId);
            if (await db.Resources.AnyAsync(x => x.Code == res.Code, ct)) throw new ConflictException($"Resource {res.Code} already exists.");
            db.Resources.Add(res);
        }
        else
        {
            res = await db.Resources.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Resource", id);
            if (r.Version is { } v) db.ExpectVersion(res, v);
            if (res.PlantId != r.PlantId) throw new ValidationFailedException(nameof(r.PlantId), "A resource cannot move between plants.");
        }
        res.Update(r.Name, r.Description, r.Type, r.WorkCenterId, r.EquipmentId, r.Units, r.HoursPerDay, r.EfficiencyPercent, r.CostRatePerHour, r.CurrencyCode);
        await db.SaveChangesAsync(ct);
        return Map(res, await ResourceNamesAsync([res], ct));
    }

    public async Task<ResourceDto> SetResourceActiveAsync(Guid id, bool active, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, ct);
        var res = await db.Resources.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Resource", id);
        if (active) res.Activate(); else res.Deactivate();
        await db.SaveChangesAsync(ct);
        return Map(res, await ResourceNamesAsync([res], ct));
    }

    public async Task<IReadOnlyList<LookupDto>> LookupAsync(string kind, Guid? parentId = null, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, ct);
        IQueryable<LookupRow> q = kind.ToLowerInvariant() switch
        {
            "plants" => db.Plants.Where(x => x.IsActive).Select(x => new LookupRow { Id = x.Id, Code = x.Code, Name = x.Name }),
            "lines" => from l in db.ProductionLines
                       join a in db.ProductionAreas on l.ProductionAreaId equals a.Id
                       join f in db.Factories on a.FactoryId equals f.Id
                       where l.IsActive && (parentId == null || f.PlantId == parentId)
                       select new LookupRow { Id = l.Id, Code = l.Code, Name = l.Name },
            "workcenters" => db.WorkCenters.Where(x => x.IsActive && (parentId == null || x.ProductionLineId == parentId)).Select(x => new LookupRow { Id = x.Id, Code = x.Code, Name = x.Name }),
            "machines" => db.Machines.Where(x => x.IsActive && (parentId == null || x.WorkCenterId == parentId)).Select(x => new LookupRow { Id = x.Id, Code = x.Code, Name = x.Name }),
            "resources" => db.Resources.Where(x => x.IsActive && (parentId == null || x.PlantId == parentId)).Select(x => new LookupRow { Id = x.Id, Code = x.Code, Name = x.Name }),
            "equipment" => db.Equipment.Where(x => x.Status != EquipmentStatus.Retired && (parentId == null || x.PlantId == parentId)).Select(x => new LookupRow { Id = x.Id, Code = x.Code, Name = x.Name }),
            "tools" => db.Tools.Where(x => x.Status != Domain.MasterData.ToolStatus.Retired).Select(x => new LookupRow { Id = x.Id, Code = x.Code, Name = x.Name }),
            "operations" => db.Operations.Where(x => x.IsActive).Select(x => new LookupRow { Id = x.Id, Code = x.Code, Name = x.Name }),
            "products" => db.Products.Where(x => x.IsActive).Select(x => new LookupRow { Id = x.Id, Code = x.Code, Name = x.Name }),
            "variants" => db.Products.Where(p => p.Id == parentId).SelectMany(p => p.Variants).Select(v => new LookupRow { Id = v.Id, Code = v.Code, Name = v.Name }),
            "units" => db.UnitsOfMeasure.Where(x => x.IsActive).Select(x => new LookupRow { Id = x.Id, Code = x.Code, Name = x.Name }),
            _ => throw new ValidationFailedException(nameof(kind), $"Unknown lookup '{kind}'."),
        };
        return await q.OrderBy(x => x.Code).Take(1000).Select(x => new LookupDto(x.Id, x.Code, x.Name)).ToListAsync(ct);
    }

    /// <summary>Projection target that EF can order by (a positional record constructor cannot be translated in ORDER BY).</summary>
    private sealed class LookupRow
    {
        public Guid Id { get; init; }
        public string Code { get; init; } = "";
        public string Name { get; init; } = "";
    }

    // ---- helpers ----------------------------------------------------------------------------------

    private async Task<bool> WorkCenterInPlantAsync(Guid workCenterId, Guid plantId, CancellationToken ct)
        => await (from w in db.WorkCenters
                  join l in db.ProductionLines on w.ProductionLineId equals l.Id
                  join a in db.ProductionAreas on l.ProductionAreaId equals a.Id
                  join f in db.Factories on a.FactoryId equals f.Id
                  where w.Id == workCenterId && f.PlantId == plantId
                  select w.Id).AnyAsync(ct);

    private async Task<List<Guid>> AncestorsAsync(Guid id, CancellationToken ct)
    {
        var chain = new List<Guid> { id };
        Guid? current = id;
        for (var i = 0; i < 50 && current is not null; i++)
        {
            current = await db.Equipment.AsNoTracking().Where(e => e.Id == current).Select(e => e.ParentEquipmentId).FirstOrDefaultAsync(ct);
            if (current is { } c) { if (chain.Contains(c)) break; chain.Add(c); }
        }
        return chain;
    }

    private sealed record Names(Dictionary<Guid, string> Plants, Dictionary<Guid, string> WorkCenters, Dictionary<Guid, string> Machines, Dictionary<Guid, string> Equipment);

    private async Task<Names> NamesAsync(IReadOnlyCollection<Equipment> rows, CancellationToken ct)
    {
        var plantIds = rows.Select(r => r.PlantId).Distinct().ToList();
        var wcIds = rows.Where(r => r.WorkCenterId != null).Select(r => r.WorkCenterId!.Value).Distinct().ToList();
        var mIds = rows.Where(r => r.MachineId != null).Select(r => r.MachineId!.Value).Distinct().ToList();
        var eIds = rows.Where(r => r.ParentEquipmentId != null).Select(r => r.ParentEquipmentId!.Value).Distinct().ToList();
        return new Names(
            await db.Plants.AsNoTracking().Where(x => plantIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Code, ct),
            await db.WorkCenters.AsNoTracking().Where(x => wcIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Code, ct),
            await db.Machines.AsNoTracking().Where(x => mIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Code, ct),
            await db.Equipment.AsNoTracking().Where(x => eIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Code, ct));
    }

    private async Task<Names> ResourceNamesAsync(IReadOnlyCollection<ManufacturingResource> rows, CancellationToken ct)
    {
        var plantIds = rows.Select(r => r.PlantId).Distinct().ToList();
        var wcIds = rows.Where(r => r.WorkCenterId != null).Select(r => r.WorkCenterId!.Value).Distinct().ToList();
        var eIds = rows.Where(r => r.EquipmentId != null).Select(r => r.EquipmentId!.Value).Distinct().ToList();
        return new Names(
            await db.Plants.AsNoTracking().Where(x => plantIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Code, ct),
            await db.WorkCenters.AsNoTracking().Where(x => wcIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Code, ct),
            [],
            await db.Equipment.AsNoTracking().Where(x => eIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Code, ct));
    }

    private static EquipmentDto Map(Equipment e, Names n) => new(e.Id, e.Code, e.Name, e.Description, e.Class, e.PlantId, n.Plants.GetValueOrDefault(e.PlantId),
        e.ParentEquipmentId, e.ParentEquipmentId is { } p ? n.Equipment.GetValueOrDefault(p) : null, e.WorkCenterId, e.WorkCenterId is { } w ? n.WorkCenters.GetValueOrDefault(w) : null,
        e.MachineId, e.MachineId is { } m ? n.Machines.GetValueOrDefault(m) : null, e.Manufacturer, e.Model, e.SerialNumber, e.AssetNumber, e.CommissionedOn, e.Status,
        e.Properties.OrderBy(x => x.Name).Select(x => new EquipmentPropertyDto(x.Name, x.Value, x.Unit)).ToList(), e.Version);

    private static ResourceDto Map(ManufacturingResource r, Names n) => new(r.Id, r.Code, r.Name, r.Description, r.Type, r.PlantId, n.Plants.GetValueOrDefault(r.PlantId),
        r.WorkCenterId, r.WorkCenterId is { } w ? n.WorkCenters.GetValueOrDefault(w) : null, r.EquipmentId, r.EquipmentId is { } e ? n.Equipment.GetValueOrDefault(e) : null,
        r.Units, r.HoursPerDay, r.EfficiencyPercent, r.CapacityHoursPerDay, r.CostRatePerHour, r.CurrencyCode, r.IsActive, r.Version);
}
