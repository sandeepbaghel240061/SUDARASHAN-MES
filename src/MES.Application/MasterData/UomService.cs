using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.MasterData;
using MES.Shared.Paging;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Application.MasterData;

public interface IUomService
{
    Task<PagedResult<UomDto>> ListAsync(PageRequest page, CancellationToken cancellationToken = default);
    Task<UomDto> CreateAsync(UomRequest request, CancellationToken cancellationToken = default);
    Task<UomDto> UpdateAsync(Guid id, UomRequest request, CancellationToken cancellationToken = default);
    Task<UomDto> SetActiveAsync(Guid id, bool active, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UomConversionDto>> ListConversionsAsync(CancellationToken cancellationToken = default);

    Task<UomConversionDto> CreateConversionAsync(
        UomConversionRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteConversionAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ConvertQuantityResult> ConvertAsync(
        decimal quantity,
        string fromCode,
        string toCode,
        CancellationToken cancellationToken = default);
}

internal sealed class UomService(IApplicationDbContext dbContext, IAccessGuard guard) : IUomService
{
    public async Task<PagedResult<UomDto>> ListAsync(PageRequest page, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Read, cancellationToken);
        var unitOfMeasureQuery = dbContext.UnitsOfMeasure.AsNoTracking();
        if (!page.IncludeInactive)
        {
            unitOfMeasureQuery = unitOfMeasureQuery.Where(unitOfMeasure => unitOfMeasure.IsActive);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var searchPattern = QueryExtensions.LikePattern(page.Search);
            unitOfMeasureQuery = unitOfMeasureQuery.Where(unitOfMeasure => EF.Functions.Like(
                unitOfMeasure.Code,
                searchPattern,
                "\\")
                || EF.Functions.Like(unitOfMeasure.Name.ToUpper(), searchPattern, "\\"));
        }
        return await unitOfMeasureQuery
            .OrderBy(unitOfMeasure => unitOfMeasure.Category)
            .ThenBy(unitOfMeasure => unitOfMeasure.Code)
            .Select(unitOfMeasure => new UomDto(
                unitOfMeasure.Id,
                unitOfMeasure.Code,
                unitOfMeasure.Name,
                unitOfMeasure.Category,
                unitOfMeasure.DecimalPlaces,
                unitOfMeasure.IsActive,
                unitOfMeasure.Version))
            .ToPagedAsync(page, cancellationToken);
    }

    public async Task<UomDto> CreateAsync(UomRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, cancellationToken);
        var unitOfMeasure = new UnitOfMeasure(request.Code, request.Name, request.Category, request.DecimalPlaces);
        if (await dbContext.UnitsOfMeasure.AnyAsync(
            existingUnitOfMeasure => existingUnitOfMeasure.Code == unitOfMeasure.Code,
            cancellationToken))
        {
            throw new ConflictException($"Unit {unitOfMeasure.Code} already exists.");
        }
        dbContext.UnitsOfMeasure.Add(unitOfMeasure);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(unitOfMeasure);
    }

    public async Task<UomDto> UpdateAsync(Guid id, UomRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, cancellationToken);
        var unitOfMeasure = await FindAsync(id, cancellationToken);
        if (request.Version is { } version)
        {
            dbContext.ExpectVersion(unitOfMeasure, version);
        }
        unitOfMeasure.Update(request.Name, request.DecimalPlaces);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(unitOfMeasure);
    }

    public async Task<UomDto> SetActiveAsync(Guid id, bool active, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, cancellationToken);
        var unitOfMeasure = await FindAsync(id, cancellationToken);
        if (active)
        {
            unitOfMeasure.Activate();
        }
        else
        {
            unitOfMeasure.Deactivate();
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(unitOfMeasure);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, cancellationToken);
        var unitOfMeasure = await FindAsync(id, cancellationToken);
        if (await dbContext.Materials.AnyAsync(material => material.BaseUomId == id, cancellationToken)
            || await dbContext.Products.AnyAsync(product => product.BaseUomId == id, cancellationToken))
        {
            throw new ConflictException(
                $"Unit {unitOfMeasure.Code} is used by materials or products. Deactivate it instead.");
        }
        var conversions = await dbContext.UomConversions
            .Where(uomConversion => uomConversion.FromUomId == id || uomConversion.ToUomId == id)
            .ToListAsync(cancellationToken);
        dbContext.UomConversions.RemoveRange(conversions);
        dbContext.UnitsOfMeasure.Remove(unitOfMeasure);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<UomConversionDto>> ListConversionsAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Read, cancellationToken);
        return await (from uomConversion in dbContext.UomConversions.AsNoTracking()
                      join unitOfMeasure in dbContext.UnitsOfMeasure on uomConversion.FromUomId equals unitOfMeasure.Id
                      join targetUnit in dbContext.UnitsOfMeasure on uomConversion.ToUomId equals targetUnit.Id
                      orderby unitOfMeasure.Code, targetUnit.Code
                      select new UomConversionDto(
                          uomConversion.Id,
                          unitOfMeasure.Id,
                          unitOfMeasure.Code,
                          targetUnit.Id,
                          targetUnit.Code,
                          uomConversion.Factor)).ToListAsync(cancellationToken);
    }

    public async Task<UomConversionDto> CreateConversionAsync(
        UomConversionRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, cancellationToken);
        var from = await FindAsync(request.FromUomId, cancellationToken);
        var to = await FindAsync(request.ToUomId, cancellationToken);
        if (from.Category != to.Category)
        {
            throw new ConflictException(
                $"{from.Code} ({from.Category}) and {to.Code} ({to.Category}) are different kinds of unit and cannot be converted.");
        }
        if (await dbContext.UomConversions.AnyAsync(
            uomConversion => (uomConversion.FromUomId == from.Id && uomConversion.ToUomId == to.Id)
                || (uomConversion.FromUomId == to.Id && uomConversion.ToUomId == from.Id),
            cancellationToken))
        {
            throw new ConflictException($"A conversion between {from.Code} and {to.Code} already exists.");
        }
        var conversion = new UomConversion(from.Id, to.Id, request.Factor);
        dbContext.UomConversions.Add(conversion);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new UomConversionDto(conversion.Id, from.Id, from.Code, to.Id, to.Code, conversion.Factor);
    }

    public async Task DeleteConversionAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, cancellationToken);
        var uomConversion = await dbContext.UomConversions.FirstOrDefaultAsync(
            existingUomConversion => existingUomConversion.Id == id,
            cancellationToken)
            ?? throw new NotFoundException("Conversion", id);
        dbContext.UomConversions.Remove(uomConversion);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<ConvertQuantityResult> ConvertAsync(
        decimal quantity,
        string fromCode,
        string toCode,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Read, cancellationToken);
        var codes = new[] { fromCode.Trim().ToUpperInvariant(), toCode.Trim().ToUpperInvariant() };
        var units = await dbContext.UnitsOfMeasure
            .AsNoTracking()
            .Where(unitOfMeasure => codes.Contains(unitOfMeasure.Code))
            .ToListAsync(cancellationToken);
        var from = units.FirstOrDefault(unitOfMeasure => unitOfMeasure.Code == codes[0])
            ?? throw new NotFoundException("Unit", codes[0]);
        var to = units.FirstOrDefault(unitOfMeasure => unitOfMeasure.Code == codes[1])
            ?? throw new NotFoundException("Unit", codes[1]);
        var converter = new UomConverter(await dbContext.UomConversions.AsNoTracking().ToListAsync(cancellationToken));
        var factor = converter.FindFactor(from.Id, to.Id)
            ?? throw new ConflictException($"No conversion path from {from.Code} to {to.Code}.");
        return new ConvertQuantityResult(
            quantity,
            from.Code,
            Math.Round(quantity * factor, to.DecimalPlaces, MidpointRounding.AwayFromZero),
            to.Code,
            factor);
    }

    private async Task<UnitOfMeasure> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        return await dbContext.UnitsOfMeasure.FirstOrDefaultAsync(
            unitOfMeasure => unitOfMeasure.Id == id,
            cancellationToken)
            ?? throw new NotFoundException("Unit of measure", id);
    }

    private static UomDto Map(UnitOfMeasure unitOfMeasure)
    {
        return new(
            unitOfMeasure.Id,
            unitOfMeasure.Code,
            unitOfMeasure.Name,
            unitOfMeasure.Category,
            unitOfMeasure.DecimalPlaces,
            unitOfMeasure.IsActive,
            unitOfMeasure.Version);
    }
}
