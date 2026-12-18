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
    Task<PagedResult<ProductSummaryDto>> ListAsync(
        PageRequest page,
        Guid? familyId = null,
        CancellationToken cancellationToken = default);

    Task<ProductDto> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ProductDto> CreateAsync(ProductRequest request, CancellationToken cancellationToken = default);
    Task<ProductDto> UpdateAsync(Guid id, ProductRequest request, CancellationToken cancellationToken = default);
    Task<ProductDto> SetActiveAsync(Guid id, bool active, CancellationToken cancellationToken = default);

    Task<ProductDto> AddRevisionAsync(
        Guid productId,
        RevisionRequest request,
        CancellationToken cancellationToken = default);

    Task<ProductDto> EditRevisionAsync(
        Guid productId,
        Guid revisionId,
        RevisionRequest request,
        CancellationToken cancellationToken = default);

    Task<ProductDto> SubmitRevisionAsync(
        Guid productId,
        Guid revisionId,
        CancellationToken cancellationToken = default);

    Task<ProductDto> ApproveRevisionAsync(
        Guid productId,
        Guid revisionId,
        ReviewRequest review,
        CancellationToken cancellationToken = default);

    Task<ProductDto> RejectRevisionAsync(
        Guid productId,
        Guid revisionId,
        ReviewRequest review,
        CancellationToken cancellationToken = default);

    Task<ProductDto> ObsoleteRevisionAsync(
        Guid productId,
        Guid revisionId,
        CancellationToken cancellationToken = default);

    Task<ProductDto> AddVariantAsync(
        Guid productId,
        VariantRequest request,
        CancellationToken cancellationToken = default);

    Task<ProductDto> UpdateVariantAsync(
        Guid productId,
        Guid variantId,
        VariantRequest request,
        CancellationToken cancellationToken = default);

    Task<ProductDto> RemoveVariantAsync(Guid productId, Guid variantId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Product master with controlled revisions. Approval requires the masterdata.approve permission and a
/// different person than the submitter (segregation of duties); every lifecycle step is audited.
/// </summary>
internal sealed class ProductService(
    IApplicationDbContext dbContext,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock) : IProductService
{
    public async Task<PagedResult<ProductSummaryDto>> ListAsync(
        PageRequest page,
        Guid? familyId = null,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Read, cancellationToken);
        var productQuery = dbContext.Products.AsNoTracking();
        if (familyId is { } familyIdValue)
        {
            productQuery = productQuery.Where(product => product.ProductFamilyId == familyIdValue);
        }
        if (!page.IncludeInactive)
        {
            productQuery = productQuery.Where(product => product.IsActive);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            productQuery = productQuery.Where(product => EF.Functions.Like(product.Code, pattern, "\\")
                || EF.Functions.Like(product.Name.ToUpper(), pattern, "\\"));
        }
        var projected = from product in productQuery
                        join family in dbContext.ProductFamilies on product.ProductFamilyId equals family.Id into families
                        from otherFamily in families.DefaultIfEmpty()
                        orderby product.Code
                        select new ProductSummaryDto(
                            product.Id,
                            product.Code,
                            product.Name,
                            product.ProductFamilyId,
                            otherFamily != null ? otherFamily.Code : null,
                            product.Industry,
                            product.IsActive,
                            product.Revisions
                                .Where(productRevision => productRevision.Status == RevisionStatus.Released)
                                .Select(productRevision => productRevision.RevisionCode)
                                .FirstOrDefault());
        return await projected.ToPagedAsync(page, cancellationToken);
    }

    public async Task<ProductDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Read, cancellationToken);
        var product = await dbContext.Products
            .AsNoTracking()
            .Include(existingProduct => existingProduct.Revisions)
            .Include(existingProduct => existingProduct.Variants)
            .FirstOrDefaultAsync(existingProduct => existingProduct.Id == id, cancellationToken)
            ?? throw new NotFoundException("Product", id);
        return Map(product);
    }

    public async Task<ProductDto> CreateAsync(ProductRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, cancellationToken);
        await ValidateReferencesAsync(request, cancellationToken);
        var product = new Product(
            request.Code,
            request.Name,
            request.Description,
            request.ProductFamilyId,
            request.BaseUomId,
            request.MaterialId,
            request.Industry);
        if (await dbContext.Products.AnyAsync(
            existingProduct => existingProduct.Code == product.Code,
            cancellationToken))
        {
            throw new ConflictException($"Product {product.Code} already exists.");
        }
        dbContext.Products.Add(product);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(product);
    }

    public async Task<ProductDto> UpdateAsync(
        Guid id,
        ProductRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, cancellationToken);
        var product = await LoadAsync(id, cancellationToken);
        if (request.Version is { } version)
        {
            dbContext.ExpectVersion(product, version);
        }
        await ValidateReferencesAsync(request, cancellationToken);
        product.Update(
            request.Name,
            request.Description,
            request.ProductFamilyId,
            request.BaseUomId,
            request.MaterialId,
            request.Industry);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(product);
    }

    public async Task<ProductDto> SetActiveAsync(Guid id, bool active, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, cancellationToken);
        var product = await LoadAsync(id, cancellationToken);
        if (active)
        {
            product.Activate();
        }
        else
        {
            product.Deactivate();
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(product);
    }

    public Task<ProductDto> AddRevisionAsync(
        Guid productId,
        RevisionRequest request,
        CancellationToken cancellationToken = default)
    {
        return MutateAsync(productId, Permissions.MasterData.Manage, product =>
            {
                var revision = product.AddRevision(
                    request.RevisionCode,
                    request.ChangeDescription,
                    request.EffectiveFrom);
                return $"Revision {revision.RevisionCode} created";
            }, cancellationToken);
    }

    public Task<ProductDto> EditRevisionAsync(
        Guid productId,
        Guid revisionId,
        RevisionRequest request,
        CancellationToken cancellationToken = default)
    {
        return MutateAsync(productId, Permissions.MasterData.Manage, product =>
            {
                var revision = product.GetRevision(revisionId);
                revision.Edit(request.ChangeDescription, request.EffectiveFrom);
                return null;
            }, cancellationToken);
    }

    public Task<ProductDto> SubmitRevisionAsync(
        Guid productId,
        Guid revisionId,
        CancellationToken cancellationToken = default)
    {
        return MutateAsync(productId, Permissions.MasterData.Manage, product =>
            {
                var revision = product.GetRevision(revisionId);
                revision.Submit(guard.ActorName, clock.UtcNow);
                return $"Revision {revision.RevisionCode} submitted for review";
            }, cancellationToken);
    }

    public Task<ProductDto> ApproveRevisionAsync(
        Guid productId,
        Guid revisionId,
        ReviewRequest review,
        CancellationToken cancellationToken = default)
    {
        return MutateAsync(productId, Permissions.MasterData.Approve, product =>
            {
                product.ReleaseRevision(revisionId, guard.ActorName, clock.UtcNow, review.Comment);
                return $"Revision {product.GetRevision(revisionId).RevisionCode} approved and released";
            }, cancellationToken);
    }

    public Task<ProductDto> RejectRevisionAsync(
        Guid productId,
        Guid revisionId,
        ReviewRequest review,
        CancellationToken cancellationToken = default)
    {
        return MutateAsync(productId, Permissions.MasterData.Approve, product =>
            {
                var revision = product.GetRevision(revisionId);
                revision.Reject(guard.ActorName, clock.UtcNow, review.Comment ?? "");
                return $"Revision {revision.RevisionCode} rejected";
            }, cancellationToken);
    }

    public Task<ProductDto> ObsoleteRevisionAsync(
        Guid productId,
        Guid revisionId,
        CancellationToken cancellationToken = default)
    {
        return MutateAsync(productId, Permissions.MasterData.Approve, product =>
            {
                var revision = product.GetRevision(revisionId);
                revision.MakeObsolete(clock.UtcNow);
                return $"Revision {revision.RevisionCode} made obsolete";
            }, cancellationToken);
    }

    public Task<ProductDto> AddVariantAsync(
        Guid productId,
        VariantRequest request,
        CancellationToken cancellationToken = default)
    {
        return MutateAsync(productId, Permissions.MasterData.Manage, product => {
            product.AddVariant(request.Code, request.Name, request.Description, request.Attributes);
            return null;
        }, cancellationToken);
    }

    public Task<ProductDto> UpdateVariantAsync(
        Guid productId,
        Guid variantId,
        VariantRequest request,
        CancellationToken cancellationToken = default)
    {
        return MutateAsync(productId, Permissions.MasterData.Manage, product =>
            {
                var productVariant = product.Variants.FirstOrDefault(
                    existingProductVariant => existingProductVariant.Id == variantId)
                    ?? throw new NotFoundException("Variant", variantId);
                productVariant.Update(request.Name, request.Description, request.Attributes);
                return null;
            }, cancellationToken);
    }

    public Task<ProductDto> RemoveVariantAsync(
        Guid productId,
        Guid variantId,
        CancellationToken cancellationToken = default)
    {
        return MutateAsync(productId, Permissions.MasterData.Manage, product => {
            product.RemoveVariant(variantId);
            return null;
        }, cancellationToken);
    }

    private async Task<ProductDto> MutateAsync(
        Guid productId,
        string permission,
        Func<Product, string?> action,
        CancellationToken cancellationToken)
    {
        await guard.DemandAsync(permission, cancellationToken);
        var product = await LoadAsync(productId, cancellationToken);
        var businessEvent = action(product);
        if (businessEvent is not null)
        {
            audit.Record(
                AuditAction.BusinessEvent,
                nameof(Product),
                product.Id.ToString(),
                $"{product.Code}: {businessEvent}");
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(product);
    }

    private async Task<Product> LoadAsync(Guid id, CancellationToken cancellationToken)
    {
        return await dbContext.Products
            .Include(product => product.Revisions)
            .Include(product => product.Variants)
            .FirstOrDefaultAsync(product => product.Id == id, cancellationToken)
               ?? throw new NotFoundException("Product", id);
    }

    private async Task ValidateReferencesAsync(ProductRequest productRequest, CancellationToken cancellationToken)
    {
        if (!await dbContext.UnitsOfMeasure.AnyAsync(
            unitOfMeasure => unitOfMeasure.Id == productRequest.BaseUomId && unitOfMeasure.IsActive,
            cancellationToken))
        {
            throw new ValidationFailedException(nameof(productRequest.BaseUomId), "Select an active unit of measure.");
        }
        if (productRequest.ProductFamilyId is { } productFamilyId
            && !await dbContext.ProductFamilies.AnyAsync(
                productFamily => productFamily.Id == productFamilyId,
                cancellationToken))
        {
            throw new ValidationFailedException(nameof(productRequest.ProductFamilyId), "Product family not found.");
        }
        if (productRequest.MaterialId is { } materialId
            && !await dbContext.Materials.AnyAsync(material => material.Id == materialId, cancellationToken))
        {
            throw new ValidationFailedException(nameof(productRequest.MaterialId), "Material not found.");
        }
    }

    private static ProductDto Map(Product product)
    {
        return new(
            product.Id,
            product.Code,
            product.Name,
            product.Description,
            product.ProductFamilyId,
            product.BaseUomId,
            product.MaterialId,
            product.Industry,
            product.IsActive,
            product.Revisions
                .OrderBy(productRevision => productRevision.CreatedAtUtc)
                .ThenBy(productRevision => productRevision.RevisionCode)
                .Select(productRevision => new ProductRevisionDto(
                    productRevision.Id,
                    productRevision.RevisionCode,
                    productRevision.ChangeDescription,
                    productRevision.Status,
                    productRevision.EffectiveFrom,
                    productRevision.EffectiveTo,
                    productRevision.SubmittedBy,
                    productRevision.SubmittedAtUtc,
                    productRevision.ApprovedBy,
                    productRevision.ApprovedAtUtc,
                    productRevision.ReviewComment,
                    productRevision.CreatedBy,
                    productRevision.CreatedAtUtc))
                .ToList(),
            product.Variants
                .OrderBy(productVariant => productVariant.Code)
                .Select(productVariant => new ProductVariantDto(
                    productVariant.Id,
                    productVariant.Code,
                    productVariant.Name,
                    productVariant.Description,
                    productVariant.Attributes))
                .ToList(),
            product.Version);
    }
}
