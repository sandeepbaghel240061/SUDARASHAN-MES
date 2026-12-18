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
    Task<PagedResult<MaterialDto>> ListAsync(PageRequest page, MaterialType? type = null, MaterialStatus? status = null, CancellationToken ct = default);
    Task<MaterialDto> GetAsync(Guid id, CancellationToken ct = default);
    Task<MaterialDto> CreateAsync(MaterialRequest request, CancellationToken ct = default);
    Task<MaterialDto> UpdateAsync(Guid id, MaterialRequest request, CancellationToken ct = default);
    Task<MaterialDto> ChangeStatusAsync(Guid id, MaterialStatus status, CancellationToken ct = default);
    Task<string> ExportCsvAsync(CancellationToken ct = default);
    /// <summary>All-or-nothing import: if any row is invalid nothing is saved and every error is reported.</summary>
    Task<ImportResult> ImportCsvAsync(string csv, CancellationToken ct = default);
}

internal sealed class MaterialService(IApplicationDbContext db, IAccessGuard guard, IAuditTrail audit) : IMaterialService
{
    public static readonly string[] CsvHeader =
        ["Code", "Name", "Description", "Type", "BaseUom", "ProductFamily", "LotControlled", "SerialControlled", "ShelfLifeDays", "ErpReference", "Status"];

    public async Task<PagedResult<MaterialDto>> ListAsync(PageRequest page, MaterialType? type = null, MaterialStatus? status = null, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Read, ct);
        var q = db.Materials.AsNoTracking();
        if (type is { } t) q = q.Where(m => m.Type == t);
        if (status is { } s) q = q.Where(m => m.Status == s);
        if (!page.IncludeInactive) q = q.Where(m => m.Status == MaterialStatus.Active || m.Status == MaterialStatus.Draft);
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var p = QueryExtensions.LikePattern(page.Search);
            q = q.Where(m => EF.Functions.Like(m.Code, p, "\\") || EF.Functions.Like(m.Name.ToUpper(), p, "\\"));
        }
        return await Project(q.OrderBy(m => m.Code)).ToPagedAsync(page, ct);
    }

    public async Task<MaterialDto> GetAsync(Guid id, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Read, ct);
        return await Project(db.Materials.AsNoTracking().Where(m => m.Id == id)).FirstOrDefaultAsync(ct) ?? throw new NotFoundException("Material", id);
    }

    public async Task<MaterialDto> CreateAsync(MaterialRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, ct);
        await ValidateReferencesAsync(r.BaseUomId, r.ProductFamilyId, ct);
        var m = new Material(r.Code, r.Name, r.Description, r.Type, r.BaseUomId, r.ProductFamilyId, r.IsLotControlled, r.IsSerialControlled, r.ShelfLifeDays, r.ErpReference);
        if (await db.Materials.AnyAsync(x => x.Code == m.Code, ct)) throw new ConflictException($"Material {m.Code} already exists.");
        db.Materials.Add(m);
        await db.SaveChangesAsync(ct);
        return await GetAsync(m.Id, ct);
    }

    public async Task<MaterialDto> UpdateAsync(Guid id, MaterialRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, ct);
        var m = await db.Materials.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Material", id);
        if (r.Version is { } v) db.ExpectVersion(m, v);
        await ValidateReferencesAsync(r.BaseUomId, r.ProductFamilyId, ct);
        m.Update(r.Name, r.Description, r.Type, r.BaseUomId, r.ProductFamilyId, r.IsLotControlled, r.IsSerialControlled, r.ShelfLifeDays, r.ErpReference);
        await db.SaveChangesAsync(ct);
        return await GetAsync(m.Id, ct);
    }

    public async Task<MaterialDto> ChangeStatusAsync(Guid id, MaterialStatus status, CancellationToken ct = default)
    {
        await guard.DemandAsync(status == MaterialStatus.Active ? Permissions.MasterData.Approve : Permissions.MasterData.Manage, ct);
        var m = await db.Materials.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Material", id);
        var from = m.Status;
        m.ChangeStatus(status);
        audit.Record(AuditAction.BusinessEvent, nameof(Material), m.Id.ToString(), $"Material {m.Code} status {from} -> {status}");
        await db.SaveChangesAsync(ct);
        return await GetAsync(m.Id, ct);
    }

    public async Task<string> ExportCsvAsync(CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Read, ct);
        var rows = await (from m in db.Materials.AsNoTracking()
                          join u in db.UnitsOfMeasure on m.BaseUomId equals u.Id
                          join f in db.ProductFamilies on m.ProductFamilyId equals f.Id into fam
                          from f in fam.DefaultIfEmpty()
                          orderby m.Code
                          select new { m, Uom = u.Code, Family = f != null ? f.Code : null }).ToListAsync(ct);
        return Csv.Write(CsvHeader, rows.Select(x => new[]
        {
            x.m.Code, x.m.Name, x.m.Description, x.m.Type.ToString(), x.Uom, x.Family,
            x.m.IsLotControlled ? "true" : "false", x.m.IsSerialControlled ? "true" : "false",
            x.m.ShelfLifeDays?.ToString(CultureInfo.InvariantCulture), x.m.ErpReference, x.m.Status.ToString(),
        }));
    }

    public async Task<ImportResult> ImportCsvAsync(string csv, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Import, ct);
        List<(int Line, string[] Fields)> rows;
        try { rows = Csv.Parse(csv); }
        catch (FormatException ex) { return new ImportResult(0, 0, [new ImportError(0, ex.Message)]); }
        if (rows.Count == 0) return new ImportResult(0, 0, [new ImportError(0, "The file is empty.")]);

        var header = rows[0].Fields.Select(h => h.Trim()).ToArray();
        var index = CsvHeader.ToDictionary(h => h, h => Array.FindIndex(header, x => string.Equals(x, h, StringComparison.OrdinalIgnoreCase)));
        var missing = new[] { "Code", "Name", "Type", "BaseUom" }.Where(h => index[h] < 0).ToList();
        if (missing.Count > 0) return new ImportResult(0, 0, [new ImportError(rows[0].Line, $"Missing required columns: {string.Join(", ", missing)}.")]);

        var uoms = await db.UnitsOfMeasure.AsNoTracking().ToDictionaryAsync(u => u.Code, u => u.Id, ct);
        var families = await db.ProductFamilies.AsNoTracking().ToDictionaryAsync(f => f.Code, f => f.Id, ct);
        var existing = await db.Materials.ToDictionaryAsync(m => m.Code, ct);

        var errors = new List<ImportError>();
        var seen = new HashSet<string>();
        int created = 0, updated = 0;
        string Get(string[] f, string col) => index[col] >= 0 && index[col] < f.Length ? f[index[col]].Trim() : "";

        foreach (var (line, f) in rows.Skip(1))
        {
            try
            {
                var code = Guard.Code(Get(f, "Code"), "Code");
                if (!seen.Add(code)) throw new DomainException($"Material {code} appears more than once in the file.");
                if (!Enum.TryParse<MaterialType>(Get(f, "Type"), true, out var type)) throw new DomainException($"Unknown material type '{Get(f, "Type")}'.");
                var uomCode = Get(f, "BaseUom").ToUpperInvariant();
                if (!uoms.TryGetValue(uomCode, out var uomId)) throw new DomainException($"Unknown unit '{uomCode}'.");
                Guid? familyId = null;
                var familyCode = Get(f, "ProductFamily").ToUpperInvariant();
                if (familyCode.Length > 0) familyId = families.TryGetValue(familyCode, out var fid) ? fid : throw new DomainException($"Unknown product family '{familyCode}'.");
                var lot = ParseBool(Get(f, "LotControlled"));
                var serial = ParseBool(Get(f, "SerialControlled"));
                var shelfText = Get(f, "ShelfLifeDays");
                int? shelf = shelfText.Length == 0 ? null : int.TryParse(shelfText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var s) ? s : throw new DomainException($"Shelf life '{shelfText}' is not a whole number.");
                var description = NullIfEmpty(Get(f, "Description"));
                var erp = NullIfEmpty(Get(f, "ErpReference"));

                if (existing.TryGetValue(code, out var material))
                {
                    material.Update(Get(f, "Name"), description, type, uomId, familyId, lot, serial, shelf, erp);
                    updated++;
                }
                else
                {
                    db.Materials.Add(new Material(code, Get(f, "Name"), description, type, uomId, familyId, lot, serial, shelf, erp));
                    created++;
                }
            }
            catch (DomainException ex)
            {
                errors.Add(new ImportError(line, ex.Message));
            }
        }

        if (errors.Count > 0) return new ImportResult(0, 0, errors); // nothing is saved; the scoped unit of work is discarded
        audit.Record(AuditAction.BusinessEvent, nameof(Material), "import", $"CSV import: {created} created, {updated} updated");
        await db.SaveChangesAsync(ct);
        return new ImportResult(created, updated, []);
    }

    private static bool ParseBool(string v) => v.Length > 0 && (v.Equals("true", StringComparison.OrdinalIgnoreCase) || v == "1" || v.Equals("yes", StringComparison.OrdinalIgnoreCase) || v.Equals("y", StringComparison.OrdinalIgnoreCase));
    private static string? NullIfEmpty(string v) => v.Length == 0 ? null : v;

    private async Task ValidateReferencesAsync(Guid uomId, Guid? familyId, CancellationToken ct)
    {
        if (!await db.UnitsOfMeasure.AnyAsync(u => u.Id == uomId && u.IsActive, ct))
            throw new ValidationFailedException(nameof(MaterialRequest.BaseUomId), "Select an active unit of measure.");
        if (familyId is { } f && !await db.ProductFamilies.AnyAsync(x => x.Id == f, ct))
            throw new ValidationFailedException(nameof(MaterialRequest.ProductFamilyId), "Product family not found.");
    }

    private IQueryable<MaterialDto> Project(IQueryable<Material> q) =>
        from m in q
        join u in db.UnitsOfMeasure on m.BaseUomId equals u.Id
        select new MaterialDto(m.Id, m.Code, m.Name, m.Description, m.Type, m.BaseUomId, u.Code, m.ProductFamilyId,
            m.IsLotControlled, m.IsSerialControlled, m.ShelfLifeDays, m.ErpReference, m.Status, m.Version);
}
