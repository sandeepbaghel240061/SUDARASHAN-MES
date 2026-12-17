using System.Globalization;
using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Common;
using MES.Domain.MasterData;
using MES.Shared.Paging;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Application.MasterData;

public interface IMaterialService
{
    Task<PagedResult<MaterialDto>> ListAsync(
        PageRequest page,
        MaterialType? type = null,
        MaterialStatus? status = null,
        CancellationToken cancellationToken = default);

    Task<MaterialDto> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<MaterialDto> CreateAsync(MaterialRequest request, CancellationToken cancellationToken = default);
    Task<MaterialDto> UpdateAsync(Guid id, MaterialRequest request, CancellationToken cancellationToken = default);
    Task<MaterialDto> ChangeStatusAsync(Guid id, MaterialStatus status, CancellationToken cancellationToken = default);
    Task<string> ExportCsvAsync(CancellationToken cancellationToken = default);
    /// <summary>All-or-nothing import: if any row is invalid nothing is saved and every error is reported.</summary>
    Task<ImportResult> ImportCsvAsync(string csv, CancellationToken cancellationToken = default);
}

internal sealed class MaterialService(
    IApplicationDbContext dbContext,
    IAccessGuard guard,
    IAuditTrail audit) : IMaterialService
{
    public static readonly string[] CsvHeader =
        [
            "Code",
            "Name",
            "Description",
            "Type",
            "BaseUom",
            "ProductFamily",
            "LotControlled",
            "SerialControlled",
            "ShelfLifeDays",
            "ErpReference",
            "Status"];

    public async Task<PagedResult<MaterialDto>> ListAsync(
        PageRequest page,
        MaterialType? type = null,
        MaterialStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Read, cancellationToken);
        var materialQuery = dbContext.Materials.AsNoTracking();
        if (type is { } materialType)
        {
            materialQuery = materialQuery.Where(material => material.Type == materialType);
        }
        if (status is { } materialStatus)
        {
            materialQuery = materialQuery.Where(material => material.Status == materialStatus);
        }
        if (!page.IncludeInactive)
        {
            materialQuery = materialQuery.Where(material => material.Status == MaterialStatus.Active
                || material.Status == MaterialStatus.Draft);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var searchPattern = QueryExtensions.LikePattern(page.Search);
            materialQuery = materialQuery.Where(material => EF.Functions.Like(material.Code, searchPattern, "\\")
                || EF.Functions.Like(material.Name.ToUpper(), searchPattern, "\\"));
        }
        return await Project(materialQuery.OrderBy(material => material.Code)).ToPagedAsync(page, cancellationToken);
    }

    public async Task<MaterialDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Read, cancellationToken);
        return await Project(dbContext.Materials
            .AsNoTracking()
            .Where(material => material.Id == id)).FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Material", id);
    }

    public async Task<MaterialDto> CreateAsync(MaterialRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, cancellationToken);
        await ValidateReferencesAsync(request.BaseUomId, request.ProductFamilyId, cancellationToken);
        var material = new Material(
            request.Code,
            request.Name,
            request.Description,
            request.Type,
            request.BaseUomId,
            request.ProductFamilyId,
            request.IsLotControlled,
            request.IsSerialControlled,
            request.ShelfLifeDays,
            request.ErpReference);
        if (await dbContext.Materials.AnyAsync(
            existingMaterial => existingMaterial.Code == material.Code,
            cancellationToken))
        {
            throw new ConflictException($"Material {material.Code} already exists.");
        }
        dbContext.Materials.Add(material);
        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetAsync(material.Id, cancellationToken);
    }

    public async Task<MaterialDto> UpdateAsync(
        Guid id,
        MaterialRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, cancellationToken);
        var material = await dbContext.Materials.FirstOrDefaultAsync(
            existingMaterial => existingMaterial.Id == id,
            cancellationToken)
            ?? throw new NotFoundException("Material", id);
        if (request.Version is { } version)
        {
            dbContext.ExpectVersion(material, version);
        }
        await ValidateReferencesAsync(request.BaseUomId, request.ProductFamilyId, cancellationToken);
        material.Update(
            request.Name,
            request.Description,
            request.Type,
            request.BaseUomId,
            request.ProductFamilyId,
            request.IsLotControlled,
            request.IsSerialControlled,
            request.ShelfLifeDays,
            request.ErpReference);
        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetAsync(material.Id, cancellationToken);
    }

    public async Task<MaterialDto> ChangeStatusAsync(
        Guid id,
        MaterialStatus status,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(
            status == MaterialStatus.Active ? Permissions.MasterData.Approve : Permissions.MasterData.Manage,
            cancellationToken);
        var material = await dbContext.Materials.FirstOrDefaultAsync(
            existingMaterial => existingMaterial.Id == id,
            cancellationToken)
            ?? throw new NotFoundException("Material", id);
        var from = material.Status;
        material.ChangeStatus(status);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(Material),
            material.Id.ToString(),
            $"Material {material.Code} status {from} -> {status}");
        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetAsync(material.Id, cancellationToken);
    }

    public async Task<string> ExportCsvAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Read, cancellationToken);
        var rows = await (from material in dbContext.Materials.AsNoTracking()
                          join unitOfMeasure in dbContext.UnitsOfMeasure on material.BaseUomId equals unitOfMeasure.Id
                          join productFamily in dbContext.ProductFamilies on material.ProductFamilyId equals productFamily.Id into family
                          from otherProductFamily in family.DefaultIfEmpty()
                          orderby material.Code
                          select new
                          {
                              Material = material,
                              Uom = unitOfMeasure.Code,
                              Family = otherProductFamily != null ? otherProductFamily.Code : null
                          }).ToListAsync(cancellationToken);
        return Csv.Write(CsvHeader, rows.Select(row => new[]
        {
            row.Material.Code,
            row.Material.Name,
            row.Material.Description,
            row.Material.Type.ToString(),
            row.Uom,
            row.Family,
            row.Material.IsLotControlled ? "true" : "false",
            row.Material.IsSerialControlled ? "true" : "false",
            row.Material.ShelfLifeDays?.ToString(CultureInfo.InvariantCulture),
            row.Material.ErpReference,
            row.Material.Status.ToString(),
        }));
    }

    public async Task<ImportResult> ImportCsvAsync(string csv, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Import, cancellationToken);
        List<(int Line, string[] Fields)> rows;
        try
        {
            rows = Csv.Parse(csv);
        }
        catch (FormatException exception)
        {
            return new ImportResult(0, 0, [new ImportError(0, exception.Message)]);
        }
        if (rows.Count == 0)
        {
            return new ImportResult(0, 0, [new ImportError(0, "The file is empty.")]);
        }

        var header = rows[0].Fields.Select(field => field.Trim()).ToArray();
        var index = CsvHeader.ToDictionary(
            columnName => columnName,
            columnName => Array.FindIndex(
                header,
                headerCell => string.Equals(headerCell, columnName, StringComparison.OrdinalIgnoreCase)));
        var missing = new[] { "Code", "Name", "Type", "BaseUom" }.Where(columnName => index[columnName] < 0).ToList();
        if (missing.Count > 0)
        {
            return new ImportResult(
                0,
                0,
                [new ImportError(rows[0].Line, $"Missing required columns: {string.Join(", ", missing)}.")]);
        }

        var unitIdsByCode = await dbContext.UnitsOfMeasure
            .AsNoTracking()
            .ToDictionaryAsync(
                unitOfMeasure => unitOfMeasure.Code,
                unitOfMeasure => unitOfMeasure.Id,
                cancellationToken);
        var families = await dbContext.ProductFamilies
            .AsNoTracking()
            .ToDictionaryAsync(
                productFamily => productFamily.Code,
                productFamily => productFamily.Id,
                cancellationToken);
        var existing = await dbContext.Materials.ToDictionaryAsync(material => material.Code, cancellationToken);

        var errors = new List<ImportError>();
        var seen = new HashSet<string>();
        int created = 0, updated = 0;
        string Get(string[] fields, string column)
        {
            return index[column] >= 0 && index[column] < fields.Length ? fields[index[column]].Trim() : "";
        }

        foreach (var (line, lineFields) in rows.Skip(1))
        {
            try
            {
                var code = Guard.Code(Get(lineFields, "Code"), "Code");
                if (!seen.Add(code))
                {
                    throw new DomainException($"Material {code} appears more than once in the file.");
                }
                if (!Enum.TryParse<MaterialType>(Get(lineFields, "Type"), true, out var type))
                {
                    throw new DomainException($"Unknown material type '{Get(lineFields, "Type")}'.");
                }
                var uomCode = Get(lineFields, "BaseUom").ToUpperInvariant();
                if (!unitIdsByCode.TryGetValue(uomCode, out var uomId))
                {
                    throw new DomainException($"Unknown unit '{uomCode}'.");
                }
                Guid? familyId = null;
                var familyCode = Get(lineFields, "ProductFamily").ToUpperInvariant();
                if (familyCode.Length > 0)
                {
                    familyId = families.TryGetValue(familyCode, out var existingFamilyId)
                        ? existingFamilyId
                        : throw new DomainException($"Unknown product family '{familyCode}'.");
                }
                var lot = ParseBool(Get(lineFields, "LotControlled"));
                var serial = ParseBool(Get(lineFields, "SerialControlled"));
                var shelfText = Get(lineFields, "ShelfLifeDays");
                int? shelf = shelfText.Length == 0 ? null
                    : int.TryParse(
                        shelfText,
                        NumberStyles.Integer,
                        CultureInfo.InvariantCulture,
                        out var parsedShelfLife) ? parsedShelfLife
                    : throw new DomainException($"Shelf life '{shelfText}' is not a whole number.");
                var description = NullIfEmpty(Get(lineFields, "Description"));
                var erpReference = NullIfEmpty(Get(lineFields, "ErpReference"));

                if (existing.TryGetValue(code, out var material))
                {
                    material.Update(
                        Get(lineFields, "Name"),
                        description,
                        type,
                        uomId,
                        familyId,
                        lot,
                        serial,
                        shelf,
                        erpReference);
                    updated++;
                }
                else
                {
                    dbContext.Materials.Add(new Material(
                        code,
                        Get(lineFields, "Name"),
                        description,
                        type,
                        uomId,
                        familyId,
                        lot,
                        serial,
                        shelf,
                        erpReference));
                    created++;
                }
            }
            catch (DomainException exception)
            {
                errors.Add(new ImportError(line, exception.Message));
            }
        }

        if (errors.Count > 0)
        {
            return new ImportResult(0, 0, errors);
        } // nothing is saved; the scoped unit of work is discarded
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(Material),
            "import",
            $"CSV import: {created} created, {updated} updated");
        await dbContext.SaveChangesAsync(cancellationToken);
        return new ImportResult(created, updated, []);
    }

    private static bool ParseBool(string text)
    {
        return text.Length > 0
            && (text.Equals("true", StringComparison.OrdinalIgnoreCase)
                || text == "1"
                || text.Equals("yes", StringComparison.OrdinalIgnoreCase)
                || text.Equals("y", StringComparison.OrdinalIgnoreCase));
    }

    private static string? NullIfEmpty(string text) => text.Length == 0 ? null : text;

    private async Task ValidateReferencesAsync(Guid uomId, Guid? familyId, CancellationToken cancellationToken)
    {
        if (!await dbContext.UnitsOfMeasure.AnyAsync(
            unitOfMeasure => unitOfMeasure.Id == uomId && unitOfMeasure.IsActive,
            cancellationToken))
        {
            throw new ValidationFailedException(nameof(MaterialRequest.BaseUomId), "Select an active unit of measure.");
        }
        if (familyId is { } familyIdValue
            && !await dbContext.ProductFamilies.AnyAsync(
                productFamily => productFamily.Id == familyIdValue,
                cancellationToken))
        {
            throw new ValidationFailedException(nameof(MaterialRequest.ProductFamilyId), "Product family not found.");
        }
    }

    private IQueryable<MaterialDto> Project(IQueryable<Material> materialQuery)
    {
        return from material in materialQuery
            join unitOfMeasure in dbContext.UnitsOfMeasure on material.BaseUomId equals unitOfMeasure.Id
            select new MaterialDto(
                material.Id,
                material.Code,
                material.Name,
                material.Description,
                material.Type,
                material.BaseUomId,
                unitOfMeasure.Code,
                material.ProductFamilyId,
                material.IsLotControlled,
                material.IsSerialControlled,
                material.ShelfLifeDays,
                material.ErpReference,
                material.Status,
                material.Version);
    }
}
