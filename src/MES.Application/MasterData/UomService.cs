using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.MasterData;
using MES.Shared.Paging;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Application.MasterData;

public interface IUomService
{
    Task<PagedResult<UomDto>> ListAsync(PageRequest page, CancellationToken ct = default);
    Task<UomDto> CreateAsync(UomRequest request, CancellationToken ct = default);
    Task<UomDto> UpdateAsync(Guid id, UomRequest request, CancellationToken ct = default);
    Task<UomDto> SetActiveAsync(Guid id, bool active, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<UomConversionDto>> ListConversionsAsync(CancellationToken ct = default);
    Task<UomConversionDto> CreateConversionAsync(UomConversionRequest request, CancellationToken ct = default);
    Task DeleteConversionAsync(Guid id, CancellationToken ct = default);
    Task<ConvertQuantityResult> ConvertAsync(decimal quantity, string fromCode, string toCode, CancellationToken ct = default);
}

internal sealed class UomService(IApplicationDbContext db, IAccessGuard guard) : IUomService
{
    public async Task<PagedResult<UomDto>> ListAsync(PageRequest page, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Read, ct);
        var q = db.UnitsOfMeasure.AsNoTracking();
        if (!page.IncludeInactive) q = q.Where(u => u.IsActive);
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var p = QueryExtensions.LikePattern(page.Search);
            q = q.Where(u => EF.Functions.Like(u.Code, p, "\\") || EF.Functions.Like(u.Name.ToUpper(), p, "\\"));
        }
        return await q.OrderBy(u => u.Category).ThenBy(u => u.Code)
            .Select(u => new UomDto(u.Id, u.Code, u.Name, u.Category, u.DecimalPlaces, u.IsActive, u.Version)).ToPagedAsync(page, ct);
    }

    public async Task<UomDto> CreateAsync(UomRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, ct);
        var uom = new UnitOfMeasure(r.Code, r.Name, r.Category, r.DecimalPlaces);
        if (await db.UnitsOfMeasure.AnyAsync(u => u.Code == uom.Code, ct)) throw new ConflictException($"Unit {uom.Code} already exists.");
        db.UnitsOfMeasure.Add(uom);
        await db.SaveChangesAsync(ct);
        return Map(uom);
    }

    public async Task<UomDto> UpdateAsync(Guid id, UomRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, ct);
        var uom = await FindAsync(id, ct);
        if (r.Version is { } v) db.ExpectVersion(uom, v);
        uom.Update(r.Name, r.DecimalPlaces);
        await db.SaveChangesAsync(ct);
        return Map(uom);
    }

    public async Task<UomDto> SetActiveAsync(Guid id, bool active, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, ct);
        var uom = await FindAsync(id, ct);
        if (active) uom.Activate(); else uom.Deactivate();
        await db.SaveChangesAsync(ct);
        return Map(uom);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, ct);
        var uom = await FindAsync(id, ct);
        if (await db.Materials.AnyAsync(m => m.BaseUomId == id, ct) || await db.Products.AnyAsync(p => p.BaseUomId == id, ct))
            throw new ConflictException($"Unit {uom.Code} is used by materials or products. Deactivate it instead.");
        var conversions = await db.UomConversions.Where(c => c.FromUomId == id || c.ToUomId == id).ToListAsync(ct);
        db.UomConversions.RemoveRange(conversions);
        db.UnitsOfMeasure.Remove(uom);
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<UomConversionDto>> ListConversionsAsync(CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Read, ct);
        return await (from c in db.UomConversions.AsNoTracking()
                      join f in db.UnitsOfMeasure on c.FromUomId equals f.Id
                      join t in db.UnitsOfMeasure on c.ToUomId equals t.Id
                      orderby f.Code, t.Code
                      select new UomConversionDto(c.Id, f.Id, f.Code, t.Id, t.Code, c.Factor)).ToListAsync(ct);
    }

    public async Task<UomConversionDto> CreateConversionAsync(UomConversionRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, ct);
        var from = await FindAsync(r.FromUomId, ct);
        var to = await FindAsync(r.ToUomId, ct);
        if (from.Category != to.Category)
            throw new ConflictException($"{from.Code} ({from.Category}) and {to.Code} ({to.Category}) are different kinds of unit and cannot be converted.");
        if (await db.UomConversions.AnyAsync(c => (c.FromUomId == from.Id && c.ToUomId == to.Id) || (c.FromUomId == to.Id && c.ToUomId == from.Id), ct))
            throw new ConflictException($"A conversion between {from.Code} and {to.Code} already exists.");
        var conversion = new UomConversion(from.Id, to.Id, r.Factor);
        db.UomConversions.Add(conversion);
        await db.SaveChangesAsync(ct);
        return new UomConversionDto(conversion.Id, from.Id, from.Code, to.Id, to.Code, conversion.Factor);
    }

    public async Task DeleteConversionAsync(Guid id, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, ct);
        var c = await db.UomConversions.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Conversion", id);
        db.UomConversions.Remove(c);
        await db.SaveChangesAsync(ct);
    }

    public async Task<ConvertQuantityResult> ConvertAsync(decimal quantity, string fromCode, string toCode, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Read, ct);
        var codes = new[] { fromCode.Trim().ToUpperInvariant(), toCode.Trim().ToUpperInvariant() };
        var units = await db.UnitsOfMeasure.AsNoTracking().Where(u => codes.Contains(u.Code)).ToListAsync(ct);
        var from = units.FirstOrDefault(u => u.Code == codes[0]) ?? throw new NotFoundException("Unit", codes[0]);
        var to = units.FirstOrDefault(u => u.Code == codes[1]) ?? throw new NotFoundException("Unit", codes[1]);
        var converter = new UomConverter(await db.UomConversions.AsNoTracking().ToListAsync(ct));
        var factor = converter.FindFactor(from.Id, to.Id) ?? throw new ConflictException($"No conversion path from {from.Code} to {to.Code}.");
        return new ConvertQuantityResult(quantity, from.Code, Math.Round(quantity * factor, to.DecimalPlaces, MidpointRounding.AwayFromZero), to.Code, factor);
    }

    private async Task<UnitOfMeasure> FindAsync(Guid id, CancellationToken ct)
        => await db.UnitsOfMeasure.FirstOrDefaultAsync(u => u.Id == id, ct) ?? throw new NotFoundException("Unit of measure", id);

    private static UomDto Map(UnitOfMeasure u) => new(u.Id, u.Code, u.Name, u.Category, u.DecimalPlaces, u.IsActive, u.Version);
}
