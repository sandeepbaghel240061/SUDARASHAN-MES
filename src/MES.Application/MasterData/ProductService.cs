using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.MasterData;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Application.MasterData;

public interface IProductService
{
    Task<PagedResult<ProductSummaryDto>> ListAsync(PageRequest page, Guid? familyId = null, CancellationToken ct = default);
    Task<ProductDto> GetAsync(Guid id, CancellationToken ct = default);
    Task<ProductDto> CreateAsync(ProductRequest request, CancellationToken ct = default);
    Task<ProductDto> UpdateAsync(Guid id, ProductRequest request, CancellationToken ct = default);
    Task<ProductDto> SetActiveAsync(Guid id, bool active, CancellationToken ct = default);

    Task<ProductDto> AddRevisionAsync(Guid productId, RevisionRequest request, CancellationToken ct = default);
    Task<ProductDto> EditRevisionAsync(Guid productId, Guid revisionId, RevisionRequest request, CancellationToken ct = default);
    Task<ProductDto> SubmitRevisionAsync(Guid productId, Guid revisionId, CancellationToken ct = default);
    Task<ProductDto> ApproveRevisionAsync(Guid productId, Guid revisionId, ReviewRequest review, CancellationToken ct = default);
    Task<ProductDto> RejectRevisionAsync(Guid productId, Guid revisionId, ReviewRequest review, CancellationToken ct = default);
    Task<ProductDto> ObsoleteRevisionAsync(Guid productId, Guid revisionId, CancellationToken ct = default);

    Task<ProductDto> AddVariantAsync(Guid productId, VariantRequest request, CancellationToken ct = default);
    Task<ProductDto> UpdateVariantAsync(Guid productId, Guid variantId, VariantRequest request, CancellationToken ct = default);
    Task<ProductDto> RemoveVariantAsync(Guid productId, Guid variantId, CancellationToken ct = default);
}

/// <summary>
/// Product master with controlled revisions. Approval requires the masterdata.approve permission and a
/// different person than the submitter (segregation of duties); every lifecycle step is audited.
/// </summary>
internal sealed class ProductService(IApplicationDbContext db, IAccessGuard guard, IAuditTrail audit, IClock clock) : IProductService
{
    public async Task<PagedResult<ProductSummaryDto>> ListAsync(PageRequest page, Guid? familyId = null, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Read, ct);
        var q = db.Products.AsNoTracking();
        if (familyId is { } f) q = q.Where(p => p.ProductFamilyId == f);
        if (!page.IncludeInactive) q = q.Where(p => p.IsActive);
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            q = q.Where(p => EF.Functions.Like(p.Code, pattern, "\\") || EF.Functions.Like(p.Name.ToUpper(), pattern, "\\"));
        }
        var projected = from p in q
                        join fam in db.ProductFamilies on p.ProductFamilyId equals fam.Id into fams
                        from fam in fams.DefaultIfEmpty()
                        orderby p.Code
                        select new ProductSummaryDto(p.Id, p.Code, p.Name, p.ProductFamilyId, fam != null ? fam.Code : null, p.Industry, p.IsActive,
                            p.Revisions.Where(r => r.Status == RevisionStatus.Released).Select(r => r.RevisionCode).FirstOrDefault());
        return await projected.ToPagedAsync(page, ct);
    }

    public async Task<ProductDto> GetAsync(Guid id, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Read, ct);
        var p = await db.Products.AsNoTracking().Include(x => x.Revisions).Include(x => x.Variants)
            .FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Product", id);
        return Map(p);
    }

    public async Task<ProductDto> CreateAsync(ProductRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, ct);
        await ValidateReferencesAsync(r, ct);
        var p = new Product(r.Code, r.Name, r.Description, r.ProductFamilyId, r.BaseUomId, r.MaterialId, r.Industry);
        if (await db.Products.AnyAsync(x => x.Code == p.Code, ct)) throw new ConflictException($"Product {p.Code} already exists.");
        db.Products.Add(p);
        await db.SaveChangesAsync(ct);
        return Map(p);
    }

    public async Task<ProductDto> UpdateAsync(Guid id, ProductRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, ct);
        var p = await LoadAsync(id, ct);
        if (r.Version is { } v) db.ExpectVersion(p, v);
        await ValidateReferencesAsync(r, ct);
        p.Update(r.Name, r.Description, r.ProductFamilyId, r.BaseUomId, r.MaterialId, r.Industry);
        await db.SaveChangesAsync(ct);
        return Map(p);
    }

    public async Task<ProductDto> SetActiveAsync(Guid id, bool active, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, ct);
        var p = await LoadAsync(id, ct);
        if (active) p.Activate(); else p.Deactivate();
        await db.SaveChangesAsync(ct);
        return Map(p);
    }

    public Task<ProductDto> AddRevisionAsync(Guid productId, RevisionRequest r, CancellationToken ct = default)
        => MutateAsync(productId, Permissions.MasterData.Manage, p =>
        {
            var rev = p.AddRevision(r.RevisionCode, r.ChangeDescription, r.EffectiveFrom);
            return $"Revision {rev.RevisionCode} created";
        }, ct);

    public Task<ProductDto> EditRevisionAsync(Guid productId, Guid revisionId, RevisionRequest r, CancellationToken ct = default)
        => MutateAsync(productId, Permissions.MasterData.Manage, p =>
        {
            var rev = p.GetRevision(revisionId);
            rev.Edit(r.ChangeDescription, r.EffectiveFrom);
            return null;
        }, ct);

    public Task<ProductDto> SubmitRevisionAsync(Guid productId, Guid revisionId, CancellationToken ct = default)
        => MutateAsync(productId, Permissions.MasterData.Manage, p =>
        {
            var rev = p.GetRevision(revisionId);
            rev.Submit(guard.ActorName, clock.UtcNow);
            return $"Revision {rev.RevisionCode} submitted for review";
        }, ct);

    public Task<ProductDto> ApproveRevisionAsync(Guid productId, Guid revisionId, ReviewRequest review, CancellationToken ct = default)
        => MutateAsync(productId, Permissions.MasterData.Approve, p =>
        {
            p.ReleaseRevision(revisionId, guard.ActorName, clock.UtcNow, review.Comment);
            return $"Revision {p.GetRevision(revisionId).RevisionCode} approved and released";
        }, ct);

    public Task<ProductDto> RejectRevisionAsync(Guid productId, Guid revisionId, ReviewRequest review, CancellationToken ct = default)
        => MutateAsync(productId, Permissions.MasterData.Approve, p =>
        {
            var rev = p.GetRevision(revisionId);
            rev.Reject(guard.ActorName, clock.UtcNow, review.Comment ?? "");
            return $"Revision {rev.RevisionCode} rejected";
        }, ct);

    public Task<ProductDto> ObsoleteRevisionAsync(Guid productId, Guid revisionId, CancellationToken ct = default)
        => MutateAsync(productId, Permissions.MasterData.Approve, p =>
        {
            var rev = p.GetRevision(revisionId);
            rev.MakeObsolete(clock.UtcNow);
            return $"Revision {rev.RevisionCode} made obsolete";
        }, ct);

    public Task<ProductDto> AddVariantAsync(Guid productId, VariantRequest r, CancellationToken ct = default)
        => MutateAsync(productId, Permissions.MasterData.Manage, p => { p.AddVariant(r.Code, r.Name, r.Description, r.Attributes); return null; }, ct);

    public Task<ProductDto> UpdateVariantAsync(Guid productId, Guid variantId, VariantRequest r, CancellationToken ct = default)
        => MutateAsync(productId, Permissions.MasterData.Manage, p =>
        {
            var v = p.Variants.FirstOrDefault(x => x.Id == variantId) ?? throw new NotFoundException("Variant", variantId);
            v.Update(r.Name, r.Description, r.Attributes);
            return null;
        }, ct);

    public Task<ProductDto> RemoveVariantAsync(Guid productId, Guid variantId, CancellationToken ct = default)
        => MutateAsync(productId, Permissions.MasterData.Manage, p => { p.RemoveVariant(variantId); return null; }, ct);

    private async Task<ProductDto> MutateAsync(Guid productId, string permission, Func<Product, string?> action, CancellationToken ct)
    {
        await guard.DemandAsync(permission, ct);
        var p = await LoadAsync(productId, ct);
        var businessEvent = action(p);
        if (businessEvent is not null) audit.Record(AuditAction.BusinessEvent, nameof(Product), p.Id.ToString(), $"{p.Code}: {businessEvent}");
        await db.SaveChangesAsync(ct);
        return Map(p);
    }

    private async Task<Product> LoadAsync(Guid id, CancellationToken ct)
        => await db.Products.Include(x => x.Revisions).Include(x => x.Variants).FirstOrDefaultAsync(x => x.Id == id, ct)
           ?? throw new NotFoundException("Product", id);

    private async Task ValidateReferencesAsync(ProductRequest r, CancellationToken ct)
    {
        if (!await db.UnitsOfMeasure.AnyAsync(u => u.Id == r.BaseUomId && u.IsActive, ct))
            throw new ValidationFailedException(nameof(r.BaseUomId), "Select an active unit of measure.");
        if (r.ProductFamilyId is { } f && !await db.ProductFamilies.AnyAsync(x => x.Id == f, ct))
            throw new ValidationFailedException(nameof(r.ProductFamilyId), "Product family not found.");
        if (r.MaterialId is { } m && !await db.Materials.AnyAsync(x => x.Id == m, ct))
            throw new ValidationFailedException(nameof(r.MaterialId), "Material not found.");
    }

    private static ProductDto Map(Product p) => new(p.Id, p.Code, p.Name, p.Description, p.ProductFamilyId, p.BaseUomId, p.MaterialId, p.Industry, p.IsActive,
        p.Revisions.OrderBy(r => r.CreatedAtUtc).ThenBy(r => r.RevisionCode).Select(r => new ProductRevisionDto(r.Id, r.RevisionCode, r.ChangeDescription, r.Status,
            r.EffectiveFrom, r.EffectiveTo, r.SubmittedBy, r.SubmittedAtUtc, r.ApprovedBy, r.ApprovedAtUtc, r.ReviewComment, r.CreatedBy, r.CreatedAtUtc)).ToList(),
        p.Variants.OrderBy(v => v.Code).Select(v => new ProductVariantDto(v.Id, v.Code, v.Name, v.Description, v.Attributes)).ToList(),
        p.Version);
}
