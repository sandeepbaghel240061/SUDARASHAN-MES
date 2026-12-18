using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.MasterData;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Application.MasterData;

public enum PartnerKind { Supplier, Customer }

/// <summary>Product families, suppliers, customers, operators, tools and operation definitions.</summary>
public interface IReferenceDataService
{
    Task<PagedResult<ProductFamilyDto>> ListFamiliesAsync(PageRequest page, CancellationToken ct = default);
    Task<ProductFamilyDto> SaveFamilyAsync(Guid? id, ProductFamilyRequest request, CancellationToken ct = default);
    Task SetFamilyActiveAsync(Guid id, bool active, CancellationToken ct = default);

    Task<PagedResult<PartnerDto>> ListPartnersAsync(PartnerKind kind, PageRequest page, CancellationToken ct = default);
    Task<PartnerDto> SavePartnerAsync(PartnerKind kind, Guid? id, PartnerRequest request, CancellationToken ct = default);
    Task SetPartnerActiveAsync(PartnerKind kind, Guid id, bool active, CancellationToken ct = default);
    Task<PartnerDto> SetSupplierApprovalAsync(Guid id, SupplierApprovalStatus status, CancellationToken ct = default);

    Task<PagedResult<OperatorDto>> ListOperatorsAsync(PageRequest page, CancellationToken ct = default);
    Task<OperatorDto> SaveOperatorAsync(Guid? id, OperatorRequest request, CancellationToken ct = default);
    Task SetOperatorActiveAsync(Guid id, bool active, CancellationToken ct = default);

    Task<PagedResult<ToolDto>> ListToolsAsync(PageRequest page, CancellationToken ct = default);
    Task<ToolDto> SaveToolAsync(Guid? id, ToolRequest request, CancellationToken ct = default);
    Task<ToolDto> SetToolStatusAsync(Guid id, ToolStatus status, CancellationToken ct = default);

    Task<PagedResult<OperationDto>> ListOperationsAsync(PageRequest page, CancellationToken ct = default);
    Task<OperationDto> SaveOperationAsync(Guid? id, OperationRequest request, CancellationToken ct = default);
    Task SetOperationActiveAsync(Guid id, bool active, CancellationToken ct = default);
}

internal sealed class ReferenceDataService(IApplicationDbContext db, IAccessGuard guard, IClock clock) : IReferenceDataService
{
    // ---- product families -----------------------------------------------------------------------

    public async Task<PagedResult<ProductFamilyDto>> ListFamiliesAsync(PageRequest page, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Read, ct);
        var q = db.ProductFamilies.AsNoTracking();
        if (!page.IncludeInactive) q = q.Where(x => x.IsActive);
        if (Search(page) is { } p) q = q.Where(x => EF.Functions.Like(x.Code, p, "\\") || EF.Functions.Like(x.Name.ToUpper(), p, "\\"));
        return await q.OrderBy(x => x.Code).Select(x => new ProductFamilyDto(x.Id, x.Code, x.Name, x.Description, x.Industry, x.IsActive, x.Version)).ToPagedAsync(page, ct);
    }

    public async Task<ProductFamilyDto> SaveFamilyAsync(Guid? id, ProductFamilyRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, ct);
        ProductFamily f;
        if (id is null)
        {
            f = new ProductFamily(r.Code, r.Name, r.Description, r.Industry);
            if (await db.ProductFamilies.AnyAsync(x => x.Code == f.Code, ct)) throw new ConflictException($"Product family {f.Code} already exists.");
            db.ProductFamilies.Add(f);
        }
        else
        {
            f = await db.ProductFamilies.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Product family", id);
            if (r.Version is { } v) db.ExpectVersion(f, v);
            f.Update(r.Name, r.Description, r.Industry);
        }
        await db.SaveChangesAsync(ct);
        return new ProductFamilyDto(f.Id, f.Code, f.Name, f.Description, f.Industry, f.IsActive, f.Version);
    }

    public async Task SetFamilyActiveAsync(Guid id, bool active, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, ct);
        var f = await db.ProductFamilies.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Product family", id);
        if (active) f.Activate(); else f.Deactivate();
        await db.SaveChangesAsync(ct);
    }

    // ---- suppliers / customers ------------------------------------------------------------------

    private IQueryable<BusinessPartner> Partners(PartnerKind kind) => kind == PartnerKind.Supplier ? db.Suppliers : db.Customers;

    public async Task<PagedResult<PartnerDto>> ListPartnersAsync(PartnerKind kind, PageRequest page, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Read, ct);
        var q = Partners(kind).AsNoTracking();
        if (!page.IncludeInactive) q = q.Where(x => x.IsActive);
        if (Search(page) is { } p) q = q.Where(x => EF.Functions.Like(x.Code, p, "\\") || EF.Functions.Like(x.Name.ToUpper(), p, "\\"));
        var result = await q.OrderBy(x => x.Code).ToPagedAsync(page, ct);
        return new PagedResult<PartnerDto>(result.Items.Select(Map).ToList(), result.TotalCount, result.Page, result.PageSize);
    }

    public async Task<PartnerDto> SavePartnerAsync(PartnerKind kind, Guid? id, PartnerRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, ct);
        BusinessPartner partner;
        if (id is null)
        {
            if (kind == PartnerKind.Supplier)
            {
                var s = new Supplier(r.Code, r.Name, r.ContactName, r.Email, r.Phone, r.CountryCode, r.ErpReference);
                if (await db.Suppliers.AnyAsync(x => x.Code == s.Code, ct)) throw new ConflictException($"Supplier {s.Code} already exists.");
                db.Suppliers.Add(s);
                partner = s;
            }
            else
            {
                var c = new Customer(r.Code, r.Name, r.ContactName, r.Email, r.Phone, r.CountryCode, r.ErpReference);
                if (await db.Customers.AnyAsync(x => x.Code == c.Code, ct)) throw new ConflictException($"Customer {c.Code} already exists.");
                db.Customers.Add(c);
                partner = c;
            }
        }
        else
        {
            partner = await Partners(kind).FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException(kind.ToString(), id);
            if (r.Version is { } v) db.ExpectVersion(partner, v);
            switch (partner)
            {
                case Supplier s: s.Update(r.Name, r.ContactName, r.Email, r.Phone, r.CountryCode, r.ErpReference); break;
                case Customer c: c.Update(r.Name, r.ContactName, r.Email, r.Phone, r.CountryCode, r.ErpReference); break;
            }
        }
        await db.SaveChangesAsync(ct);
        return Map(partner);
    }

    public async Task SetPartnerActiveAsync(PartnerKind kind, Guid id, bool active, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, ct);
        var partner = await Partners(kind).FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException(kind.ToString(), id);
        if (active) partner.Activate(); else partner.Deactivate();
        await db.SaveChangesAsync(ct);
    }

    public async Task<PartnerDto> SetSupplierApprovalAsync(Guid id, SupplierApprovalStatus status, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Approve, ct);
        var s = await db.Suppliers.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Supplier", id);
        s.SetApprovalStatus(status);
        await db.SaveChangesAsync(ct);
        return Map(s);
    }

    private static PartnerDto Map(BusinessPartner p) => new(p.Id, p.Code, p.Name, p.ContactName, p.Email, p.Phone, p.CountryCode, p.ErpReference, p.IsActive,
        (p as Supplier)?.ApprovalStatus, p.Version);

    // ---- operators ------------------------------------------------------------------------------

    public async Task<PagedResult<OperatorDto>> ListOperatorsAsync(PageRequest page, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Read, ct);
        var q = db.Operators.AsNoTracking();
        if (!page.IncludeInactive) q = q.Where(x => x.IsActive);
        if (Search(page) is { } p) q = q.Where(x => EF.Functions.Like(x.EmployeeNumber, p, "\\") || EF.Functions.Like(x.LastName.ToUpper(), p, "\\") || EF.Functions.Like(x.FirstName.ToUpper(), p, "\\"));
        return await q.OrderBy(x => x.EmployeeNumber)
            .Select(x => new OperatorDto(x.Id, x.EmployeeNumber, x.FirstName, x.LastName, x.PlantId, x.BadgeId, x.UserId, x.IsActive, x.Version)).ToPagedAsync(page, ct);
    }

    public async Task<OperatorDto> SaveOperatorAsync(Guid? id, OperatorRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, ct);
        if (r.PlantId is { } plantId && !await db.Plants.AnyAsync(x => x.Id == plantId, ct)) throw new NotFoundException("Plant", plantId);
        if (!string.IsNullOrWhiteSpace(r.BadgeId) && await db.Operators.AnyAsync(x => x.BadgeId == r.BadgeId.Trim() && x.Id != id, ct))
            throw new ConflictException($"Badge {r.BadgeId} is already assigned to another operator.");
        Operator o;
        if (id is null)
        {
            o = new Operator(r.EmployeeNumber, r.FirstName, r.LastName, r.PlantId, r.BadgeId, r.UserId);
            if (await db.Operators.AnyAsync(x => x.EmployeeNumber == o.EmployeeNumber, ct)) throw new ConflictException($"Operator {o.EmployeeNumber} already exists.");
            db.Operators.Add(o);
        }
        else
        {
            o = await db.Operators.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Operator", id);
            if (r.Version is { } v) db.ExpectVersion(o, v);
            o.Update(r.FirstName, r.LastName, r.PlantId, r.BadgeId, r.UserId);
        }
        await db.SaveChangesAsync(ct);
        return new OperatorDto(o.Id, o.EmployeeNumber, o.FirstName, o.LastName, o.PlantId, o.BadgeId, o.UserId, o.IsActive, o.Version);
    }

    public async Task SetOperatorActiveAsync(Guid id, bool active, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, ct);
        var o = await db.Operators.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Operator", id);
        if (active) o.Activate(); else o.Deactivate();
        await db.SaveChangesAsync(ct);
    }

    // ---- tools ----------------------------------------------------------------------------------

    public async Task<PagedResult<ToolDto>> ListToolsAsync(PageRequest page, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Read, ct);
        var q = db.Tools.AsNoTracking();
        if (!page.IncludeInactive) q = q.Where(x => x.Status != ToolStatus.Retired);
        if (Search(page) is { } p) q = q.Where(x => EF.Functions.Like(x.Code, p, "\\") || EF.Functions.Like(x.Name.ToUpper(), p, "\\"));
        var result = await q.OrderBy(x => x.Code).ToPagedAsync(page, ct);
        return new PagedResult<ToolDto>(result.Items.Select(Map).ToList(), result.TotalCount, result.Page, result.PageSize);
    }

    public async Task<ToolDto> SaveToolAsync(Guid? id, ToolRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, ct);
        Tool t;
        if (id is null)
        {
            t = new Tool(r.Code, r.Name, r.ToolType, r.SerialNumber, r.PlantId, r.CalibrationDueOn);
            if (await db.Tools.AnyAsync(x => x.Code == t.Code, ct)) throw new ConflictException($"Tool {t.Code} already exists.");
            db.Tools.Add(t);
        }
        else
        {
            t = await db.Tools.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Tool", id);
            if (r.Version is { } v) db.ExpectVersion(t, v);
            t.Update(r.Name, r.ToolType, r.SerialNumber, r.PlantId, r.CalibrationDueOn);
        }
        await db.SaveChangesAsync(ct);
        return Map(t);
    }

    public async Task<ToolDto> SetToolStatusAsync(Guid id, ToolStatus status, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, ct);
        var t = await db.Tools.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Tool", id);
        t.ChangeStatus(status);
        await db.SaveChangesAsync(ct);
        return Map(t);
    }

    private ToolDto Map(Tool t) => new(t.Id, t.Code, t.Name, t.ToolType, t.SerialNumber, t.PlantId, t.CalibrationDueOn, t.Status,
        t.IsCalibrationOverdue(DateOnly.FromDateTime(clock.UtcNow.UtcDateTime)), t.Version);

    // ---- operation definitions ------------------------------------------------------------------

    public async Task<PagedResult<OperationDto>> ListOperationsAsync(PageRequest page, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Read, ct);
        var q = db.Operations.AsNoTracking();
        if (!page.IncludeInactive) q = q.Where(x => x.IsActive);
        if (Search(page) is { } p) q = q.Where(x => EF.Functions.Like(x.Code, p, "\\") || EF.Functions.Like(x.Name.ToUpper(), p, "\\"));
        return await q.OrderBy(x => x.Code).Select(x => new OperationDto(x.Id, x.Code, x.Name, x.Description, x.Type, x.SetupTimeSeconds, x.CycleTimeSeconds,
            x.DefaultWorkCenterId, x.RequiresQualityCheck, x.IsActive, x.Version)).ToPagedAsync(page, ct);
    }

    public async Task<OperationDto> SaveOperationAsync(Guid? id, OperationRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, ct);
        if (r.DefaultWorkCenterId is { } wc && !await db.WorkCenters.AnyAsync(x => x.Id == wc, ct)) throw new NotFoundException("Work center", wc);
        OperationDefinition o;
        if (id is null)
        {
            o = new OperationDefinition(r.Code, r.Name, r.Description, r.Type, r.SetupTimeSeconds, r.CycleTimeSeconds, r.DefaultWorkCenterId, r.RequiresQualityCheck);
            if (await db.Operations.AnyAsync(x => x.Code == o.Code, ct)) throw new ConflictException($"Operation {o.Code} already exists.");
            db.Operations.Add(o);
        }
        else
        {
            o = await db.Operations.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Operation", id);
            if (r.Version is { } v) db.ExpectVersion(o, v);
            o.Update(r.Name, r.Description, r.Type, r.SetupTimeSeconds, r.CycleTimeSeconds, r.DefaultWorkCenterId, r.RequiresQualityCheck);
        }
        await db.SaveChangesAsync(ct);
        return new OperationDto(o.Id, o.Code, o.Name, o.Description, o.Type, o.SetupTimeSeconds, o.CycleTimeSeconds, o.DefaultWorkCenterId, o.RequiresQualityCheck, o.IsActive, o.Version);
    }

    public async Task SetOperationActiveAsync(Guid id, bool active, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, ct);
        var o = await db.Operations.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Operation", id);
        if (active) o.Activate(); else o.Deactivate();
        await db.SaveChangesAsync(ct);
    }

    private static string? Search(PageRequest page) => string.IsNullOrWhiteSpace(page.Search) ? null : QueryExtensions.LikePattern(page.Search);
}
