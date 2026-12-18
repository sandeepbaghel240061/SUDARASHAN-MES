using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Engineering;
using MES.Domain.MasterData;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Engineering;

public interface IBomService
{
    Task<PagedResult<BomSummaryDto>> ListAsync(
        PageRequest page,
        Guid? productId = null,
        BomUsage? usage = null,
        CancellationToken cancellationToken = default);

    Task<BomDto> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<BomDto> CreateAsync(BomRequest request, CancellationToken cancellationToken = default);
    Task<BomDto> UpdateAsync(Guid id, BomRequest request, CancellationToken cancellationToken = default);
    Task<BomDto> SetActiveAsync(Guid id, bool active, CancellationToken cancellationToken = default);

    Task<BomDto> DeriveManufacturingBomAsync(
        Guid engineeringBomId,
        DeriveBomRequest request,
        CancellationToken cancellationToken = default);

    Task<BomRevisionDetailDto> GetRevisionAsync(
        Guid bomId,
        Guid revisionId,
        CancellationToken cancellationToken = default);

    Task<BomDto> AddRevisionAsync(
        Guid bomId,
        EngineeringRevisionRequest request,
        CancellationToken cancellationToken = default);

    Task<BomDto> EditRevisionAsync(
        Guid bomId,
        Guid revisionId,
        EngineeringRevisionRequest request,
        CancellationToken cancellationToken = default);

    Task<BomDto> SubmitRevisionAsync(Guid bomId, Guid revisionId, CancellationToken cancellationToken = default);

    Task<BomDto> ApproveRevisionAsync(
        Guid bomId,
        Guid revisionId,
        EngineeringReviewRequest review,
        CancellationToken cancellationToken = default);

    Task<BomDto> RejectRevisionAsync(
        Guid bomId,
        Guid revisionId,
        EngineeringReviewRequest review,
        CancellationToken cancellationToken = default);

    Task<BomDto> ObsoleteRevisionAsync(Guid bomId, Guid revisionId, CancellationToken cancellationToken = default);

    Task<BomRevisionDetailDto> AddItemAsync(
        Guid bomId,
        Guid revisionId,
        BomItemRequest request,
        CancellationToken cancellationToken = default);

    Task<BomRevisionDetailDto> UpdateItemAsync(
        Guid bomId,
        Guid revisionId,
        Guid itemId,
        BomItemRequest request,
        CancellationToken cancellationToken = default);

    Task<BomRevisionDetailDto> RemoveItemAsync(
        Guid bomId,
        Guid revisionId,
        Guid itemId,
        CancellationToken cancellationToken = default);

    Task<BomRevisionDetailDto> ReorderItemsAsync(
        Guid bomId,
        Guid revisionId,
        ReorderRequest request,
        CancellationToken cancellationToken = default);

    Task<BomRevisionDetailDto> AddSubstituteAsync(
        Guid bomId,
        Guid revisionId,
        Guid itemId,
        SubstituteRequest request,
        CancellationToken cancellationToken = default);

    Task<BomRevisionDetailDto> RemoveSubstituteAsync(
        Guid bomId,
        Guid revisionId,
        Guid itemId,
        Guid substituteId,
        CancellationToken cancellationToken = default);

    Task<ExplosionDto> ExplodeAsync(
        Guid bomId,
        ExplosionRequest request,
        CancellationToken cancellationToken = default);

    Task<BomValidationDto> ValidateAsync(Guid bomId, Guid revisionId, CancellationToken cancellationToken = default);

    Task<BomComparisonDto> CompareAsync(
        Guid leftRevisionId,
        Guid rightRevisionId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WhereUsedDto>> WhereUsedAsync(
        Guid materialId,
        bool multiLevel,
        bool includeHistory,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MaterialOptionDto>> SearchMaterialsAsync(
        string? search,
        int take = 50,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Bill-of-materials management: BOM headers, controlled revisions with approval and segregation of duties,
/// item editing (substitutes, alternates, operation mapping), multi-level explosion with quantity calculation,
/// validation, comparison and where-used analysis.
/// </summary>
internal sealed class BomService(
    EngineeringData data,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock) : IBomService
{
    private IApplicationDbContext Db => data.Db;

    public async Task<PagedResult<BomSummaryDto>> ListAsync(
        PageRequest page,
        Guid? productId = null,
        BomUsage? usage = null,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, cancellationToken);
        var bomQuery = Db.Boms.AsNoTracking();
        if (productId is { } productIdValue)
        {
            bomQuery = bomQuery.Where(bom => bom.ProductId == productIdValue);
        }
        if (usage is { } bomUsage)
        {
            bomQuery = bomQuery.Where(bom => bom.Usage == bomUsage);
        }
        if (!page.IncludeInactive)
        {
            bomQuery = bomQuery.Where(bom => bom.IsActive);
        }
        var rows = from bom in bomQuery
                   join product in Db.Products on bom.ProductId equals product.Id
                   join plant in Db.Plants on bom.PlantId equals plant.Id into plants
                   from otherPlant in plants.DefaultIfEmpty()
                   select new
                   {
                       Bom = bom,
                       product.Code,
                       ProductName = product.Name,
                       PlantCode = otherPlant != null ? otherPlant.Code : null
                   };
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            rows = rows.Where(row => EF.Functions.Like(row.Code, pattern, "\\")
                || EF.Functions.Like(row.Bom.Name.ToUpper(), pattern, "\\")
                || EF.Functions.Like(row.ProductName.ToUpper(), pattern, "\\"));
        }
        var total = await rows.CountAsync(cancellationToken);
        var pageRows = await rows
            .OrderBy(row => row.Code)
            .ThenBy(row => row.Bom.Usage)
            .ThenBy(row => row.Bom.Alternative)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .ToListAsync(cancellationToken);
        var ids = pageRows.Select(pageRow => pageRow.Bom.Id).ToList();
        var revisions = await Db.Boms
            .AsNoTracking()
            .Where(bom => ids.Contains(bom.Id))
            .SelectMany(bom => bom.Revisions)
            .ToListAsync(cancellationToken);
        var variantIds = pageRows
            .Where(pageRow => pageRow.Bom.ProductVariantId != null)
            .Select(pageRow => pageRow.Bom.ProductVariantId!.Value)
            .ToList();
        var variants = await VariantCodesAsync(variantIds, cancellationToken);
        var now = clock.UtcNow;
        var items = pageRows.Select(pageRow =>
        {
            var revisionsOfBom = revisions.Where(bomRevision => bomRevision.BomId == pageRow.Bom.Id).ToList();
            var effective = RevisionRules.EffectiveAt(revisionsOfBom, now);
            var open = revisionsOfBom.FirstOrDefault(
                bomRevision => bomRevision.Status is RevisionStatus.Draft or RevisionStatus.InReview);
            return new BomSummaryDto(
                pageRow.Bom.Id,
                pageRow.Bom.ProductId,
                pageRow.Code,
                pageRow.ProductName,
                pageRow.Bom.Usage,
                pageRow.Bom.PlantId,
                pageRow.PlantCode,
                pageRow.Bom.ProductVariantId,
                pageRow.Bom.ProductVariantId is { } productVariantId
                    ? variants.GetValueOrDefault(productVariantId)
                    : null,
                pageRow.Bom.Alternative,
                pageRow.Bom.Name,
                pageRow.Bom.IsActive,
                effective?.RevisionCode,
                open?.RevisionCode,
                open?.Status);
        }).ToList();
        return new PagedResult<BomSummaryDto>(items, total, page.SafePage, page.SafePageSize);
    }

    public async Task<BomDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, cancellationToken);
        return await MapAsync(await data.LoadBomAsync(id, cancellationToken, tracking: false), cancellationToken);
    }

    public async Task<BomDto> CreateAsync(BomRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, cancellationToken);
        await ValidateHeaderAsync(request, cancellationToken);
        var bom = new Bom(
            request.ProductId,
            request.Usage,
            request.PlantId,
            request.ProductVariantId,
            request.Alternative,
            request.Name,
            request.Description,
            request.BaseQuantity,
            request.BaseUomId,
            request.YieldPercent);
        await EnsureUniqueScopeAsync(bom, cancellationToken);
        bom.AddRevision("A", "Initial revision", null, null);
        Db.Boms.Add(bom);
        await Db.SaveChangesAsync(cancellationToken);
        return await MapAsync(bom, cancellationToken);
    }

    public async Task<BomDto> UpdateAsync(Guid id, BomRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, cancellationToken);
        var bom = await data.LoadBomAsync(id, cancellationToken);
        if (request.Version is { } version)
        {
            Db.ExpectVersion(bom, version);
        }
        if (request.ProductId != bom.ProductId
            || request.Usage != bom.Usage
            || request.PlantId != bom.PlantId
            || request.ProductVariantId != bom.ProductVariantId
            || request.Alternative != bom.Alternative)
        {
            throw new ValidationFailedException(
                nameof(request.ProductId),
                "Product, usage, plant, variant and alternative identify the BOM and cannot be changed. Create a new BOM instead.");
        }
        if (!await Db.UnitsOfMeasure.AnyAsync(
            unitOfMeasure => unitOfMeasure.Id == request.BaseUomId,
            cancellationToken))
        {
            throw new ValidationFailedException(nameof(request.BaseUomId), "Unit of measure not found.");
        }
        if (bom.Revisions.Any(bomRevision => bomRevision.Status is RevisionStatus.Released or RevisionStatus.Superseded)
            && (request.BaseQuantity != bom.BaseQuantity
                || request.BaseUomId != bom.BaseUomId
                || request.YieldPercent != bom.YieldPercent))
        {
            throw new ConflictException(
                "Base quantity, unit and yield of a BOM with released revisions cannot change, because they scale every released quantity. Create a new BOM or alternative.");
        }
        bom.Update(request.Name, request.Description, request.BaseQuantity, request.BaseUomId, request.YieldPercent);
        await Db.SaveChangesAsync(cancellationToken);
        return await MapAsync(bom, cancellationToken);
    }

    public async Task<BomDto> SetActiveAsync(Guid id, bool active, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, cancellationToken);
        var bom = await data.LoadBomAsync(id, cancellationToken);
        if (active)
        {
            bom.Activate();
        }
        else
        {
            bom.Deactivate();
        }
        await Db.SaveChangesAsync(cancellationToken);
        return await MapAsync(bom, cancellationToken);
    }

    public async Task<BomDto> DeriveManufacturingBomAsync(
        Guid engineeringBomId,
        DeriveBomRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, cancellationToken);
        var engineeringBom = await data.LoadBomAsync(engineeringBomId, cancellationToken, tracking: false);
        if (engineeringBom.Usage != BomUsage.Engineering)
        {
            throw new ConflictException("A manufacturing BOM can only be derived from an engineering BOM.");
        }
        var source = request.SourceRevisionId is { } sessionId ? engineeringBom.GetRevision(sessionId)
            : engineeringBom.EffectiveRevision(clock.UtcNow)
                ?? engineeringBom.Revisions
                    .Where(bomRevision => bomRevision.Status == RevisionStatus.Released)
                    .OrderByDescending(bomRevision => bomRevision.EffectiveFrom)
                    .FirstOrDefault()
                ?? throw new ConflictException("The engineering BOM has no released revision to derive from.");
        if (request.PlantId is { } plant
            && !await Db.Plants.AnyAsync(existingPlant => existingPlant.Id == plant, cancellationToken))
        {
            throw new ValidationFailedException(nameof(request.PlantId), "Plant not found.");
        }
        var existing = await Db.Boms
            .Where(bom => bom.ProductId == engineeringBom.ProductId
                && bom.Usage == BomUsage.Manufacturing
                && bom.PlantId == request.PlantId
                && bom.ProductVariantId == engineeringBom.ProductVariantId)
            .Select(bom => bom.Alternative)
            .ToListAsync(cancellationToken);
        var alternative = existing.Count == 0 ? 1 : existing.Max() + 1;
        var manufacturingBom = new Bom(
            engineeringBom.ProductId,
            BomUsage.Manufacturing,
            request.PlantId,
            engineeringBom.ProductVariantId,
            alternative,
            string.IsNullOrWhiteSpace(request.Name) ? $"{engineeringBom.Name} (MBOM)" : request.Name,
            $"Derived from engineering BOM {engineeringBom.Name} rev {source.RevisionCode}",
            engineeringBom.BaseQuantity,
            engineeringBom.BaseUomId,
            engineeringBom.YieldPercent);
        manufacturingBom.MarkDerivedFrom(engineeringBom.Id);
        var revision = manufacturingBom.AddRevision(
            "A",
            $"Derived from EBOM {engineeringBom.Name} rev {source.RevisionCode}",
            null,
            null);
        foreach (var item in source.Items.OrderBy(bomItem => bomItem.ItemNumber))
        {
            var copy = revision.AddItem(item.ToData());
            foreach (var bomItemSubstitute in item.Substitutes)
            {
                copy.AddSubstitute(
                    bomItemSubstitute.MaterialId,
                    bomItemSubstitute.QuantityFactor,
                    bomItemSubstitute.Priority,
                    bomItemSubstitute.Reason,
                    bomItemSubstitute.ValidFrom,
                    bomItemSubstitute.ValidTo);
            }
        }
        Db.Boms.Add(manufacturingBom);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(Bom),
            manufacturingBom.Id.ToString(),
            $"Manufacturing BOM derived from engineering BOM {engineeringBom.Name} rev {source.RevisionCode}");
        await Db.SaveChangesAsync(cancellationToken);
        return await MapAsync(manufacturingBom, cancellationToken);
    }

    // ---- revisions --------------------------------------------------------------------------------

    public async Task<BomRevisionDetailDto> GetRevisionAsync(
        Guid bomId,
        Guid revisionId,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, cancellationToken);
        var bom = await data.LoadBomAsync(bomId, cancellationToken, tracking: false);
        return await MapRevisionAsync(bom, bom.GetRevision(revisionId), cancellationToken);
    }

    public Task<BomDto> AddRevisionAsync(
        Guid bomId,
        EngineeringRevisionRequest request,
        CancellationToken cancellationToken = default)
    {
        return MutateAsync(bomId, Permissions.Engineering.Manage, bom =>
            {
                var copyFrom = request.CopyFromRevisionId ?? bom.Revisions
                    .Where(bomRevision => bomRevision.Status != RevisionStatus.Rejected)
                    .OrderByDescending(bomRevision => bomRevision.CreatedAtUtc)
                    .Select(bomRevision => (Guid?)bomRevision.Id)
                    .FirstOrDefault();
                var revision = bom.AddRevision(
                    request.RevisionCode,
                    request.ChangeDescription,
                    request.EffectiveFrom,
                    copyFrom);
                return $"Revision {revision.RevisionCode} created";
            }, cancellationToken);
    }

    public Task<BomDto> EditRevisionAsync(
        Guid bomId,
        Guid revisionId,
        EngineeringRevisionRequest request,
        CancellationToken cancellationToken = default)
    {
        return MutateAsync(bomId, Permissions.Engineering.Manage, bom => {
            bom.GetRevision(revisionId).Edit(request.ChangeDescription, request.EffectiveFrom);
            return null;
        }, cancellationToken);
    }

    public async Task<BomDto> SubmitRevisionAsync(
        Guid bomId,
        Guid revisionId,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, cancellationToken);
        var bom = await data.LoadBomAsync(bomId, cancellationToken);
        var revision = bom.GetRevision(revisionId);
        var validation = await ValidateLoadedAsync(bom, revision, cancellationToken);
        if (!validation.CanSubmit)
        {
            throw new ConflictException("The revision has validation errors: " + string.Join(
                " ",
                validation.Issues
                    .Where(issueDto => issueDto.Severity == IssueSeverity.Error)
                    .Select(issueDto => (issueDto.ItemNumber is null
                        ? ""
                        : $"Item {issueDto.ItemNumber}: ") + issueDto.Message)));
        }
        revision.Submit(guard.ActorName, clock.UtcNow);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(Bom),
            bom.Id.ToString(),
            $"{bom.Describe()}: revision {revision.RevisionCode} submitted for review");
        await Db.SaveChangesAsync(cancellationToken);
        return await MapAsync(bom, cancellationToken);
    }

    public Task<BomDto> ApproveRevisionAsync(
        Guid bomId,
        Guid revisionId,
        EngineeringReviewRequest review,
        CancellationToken cancellationToken = default)
    {
        return MutateAsync(bomId, Permissions.Engineering.Approve, bom =>
            {
                bom.ReleaseRevision(revisionId, guard.ActorName, clock.UtcNow, review.Comment);
                return $"Revision {bom.GetRevision(revisionId).RevisionCode} approved and released";
            }, cancellationToken);
    }

    public Task<BomDto> RejectRevisionAsync(
        Guid bomId,
        Guid revisionId,
        EngineeringReviewRequest review,
        CancellationToken cancellationToken = default)
    {
        return MutateAsync(bomId, Permissions.Engineering.Approve, bom =>
            {
                var revision = bom.GetRevision(revisionId);
                revision.Reject(guard.ActorName, clock.UtcNow, review.Comment ?? "");
                return $"Revision {revision.RevisionCode} rejected";
            }, cancellationToken);
    }

    public Task<BomDto> ObsoleteRevisionAsync(
        Guid bomId,
        Guid revisionId,
        CancellationToken cancellationToken = default)
    {
        return MutateAsync(bomId, Permissions.Engineering.Approve, bom =>
            {
                var revision = bom.GetRevision(revisionId);
                revision.MakeObsolete(clock.UtcNow);
                return $"Revision {revision.RevisionCode} made obsolete";
            }, cancellationToken);
    }

    // ---- items ------------------------------------------------------------------------------------

    public async Task<BomRevisionDetailDto> AddItemAsync(
        Guid bomId,
        Guid revisionId,
        BomItemRequest request,
        CancellationToken cancellationToken = default)
    {
        var secondData = await ItemDataAsync(request, cancellationToken);
        return await MutateItemsAsync(bomId, revisionId, revision => revision.AddItem(secondData), cancellationToken);
    }

    public async Task<BomRevisionDetailDto> UpdateItemAsync(
        Guid bomId,
        Guid revisionId,
        Guid itemId,
        BomItemRequest request,
        CancellationToken cancellationToken = default)
    {
        var secondData = await ItemDataAsync(request, cancellationToken);
        return await MutateItemsAsync(
            bomId,
            revisionId,
            revision => revision.UpdateItem(itemId, secondData),
            cancellationToken);
    }

    public Task<BomRevisionDetailDto> RemoveItemAsync(
        Guid bomId,
        Guid revisionId,
        Guid itemId,
        CancellationToken cancellationToken = default)
    {
        return MutateItemsAsync(bomId, revisionId, revision => revision.RemoveItem(itemId), cancellationToken);
    }

    public Task<BomRevisionDetailDto> ReorderItemsAsync(
        Guid bomId,
        Guid revisionId,
        ReorderRequest request,
        CancellationToken cancellationToken = default)
    {
        return MutateItemsAsync(
            bomId,
            revisionId,
            revision => revision.Reorder(request.ItemIds),
            cancellationToken,
            twoPhase: true);
    }

    public async Task<BomRevisionDetailDto> AddSubstituteAsync(
        Guid bomId,
        Guid revisionId,
        Guid itemId,
        SubstituteRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!await Db.Materials.AnyAsync(material => material.Id == request.MaterialId, cancellationToken))
        {
            throw new ValidationFailedException(nameof(request.MaterialId), "Material not found.");
        }
        return await MutateItemsAsync(bomId, revisionId, revision =>
        {
            revision.EnsureEditable();
            revision
                .GetItem(itemId)
                .AddSubstitute(
                    request.MaterialId,
                    request.QuantityFactor,
                    request.Priority,
                    request.Reason,
                    request.ValidFrom,
                    request.ValidTo);
        }, cancellationToken);
    }

    public Task<BomRevisionDetailDto> RemoveSubstituteAsync(
        Guid bomId,
        Guid revisionId,
        Guid itemId,
        Guid substituteId,
        CancellationToken cancellationToken = default)
    {
        return MutateItemsAsync(bomId, revisionId, revision =>
            {
                revision.EnsureEditable();
                revision.GetItem(itemId).RemoveSubstitute(substituteId);
            }, cancellationToken);
    }

    // ---- analysis ---------------------------------------------------------------------------------

    public async Task<ExplosionDto> ExplodeAsync(
        Guid bomId,
        ExplosionRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, cancellationToken);
        var bom = await data.LoadBomAsync(bomId, cancellationToken, tracking: false);
        var at = request.At ?? clock.UtcNow;
        var revision = request.RevisionId is { } roleId ? bom.GetRevision(roleId)
            : bom.EffectiveRevision(at)
                ?? throw new ConflictException(
                    $"BOM {bom.Name} has no revision effective at {at:yyyy-MM-dd}. Pick a revision to preview.");
        string? attributes = null;
        if (request.ProductVariantId is { } variantId)
        {
            var product = await Db.Products
                .AsNoTracking()
                .Include(existingProduct => existingProduct.Variants)
                .FirstAsync(existingProduct => existingProduct.Id == bom.ProductId, cancellationToken);
            attributes = (product.Variants.FirstOrDefault(productVariant => productVariant.Id == variantId)
                ?? throw new ValidationFailedException(
                    nameof(request.ProductVariantId),
                    "Variant not found on this product.")).Attributes
                ?? "";
        }
        var resolver = await data.ChildResolverAsync(revision.Items, bom.Usage, bom.PlantId, at, cancellationToken);
        var converter = await data.UomConverterAsync(cancellationToken);
        var result = BomExplosion.Explode(
            BomSelector.ToStructure(bom, revision),
            request.Quantity,
            new ExplosionOptions(at, attributes, request.Alternates),
            resolver,
            converter.FindFactor);

        var materials = await data.MaterialsAsync(
            result.Lines.Select(explodedLine => explodedLine.Item.MaterialId),
            cancellationToken);
        var unitCodes = await data.UomCodesAsync(cancellationToken);
        var secondProduct = await Db.Products
            .AsNoTracking()
            .Where(product => product.Id == bom.ProductId)
            .Select(product => product.Code)
            .FirstAsync(cancellationToken);
        return new ExplosionDto(
            bom.Id,
            bom.Name,
            secondProduct,
            revision.RevisionCode,
            request.Quantity,
            unitCodes.GetValueOrDefault(bom.BaseUomId, "?"),
            at,
            result.Lines.Select(explodedLine =>
            {
                var materialInfo = materials.GetValueOrDefault(explodedLine.Item.MaterialId);
                return new ExplodedLineDto(
                    explodedLine.Level,
                    explodedLine.Path,
                    explodedLine.ParentPath,
                    explodedLine.Item.ItemNumber,
                    explodedLine.Item.MaterialId,
                    materialInfo?.Code ?? "?",
                    materialInfo?.Name ?? "Unknown material",
                    explodedLine.RequiredQuantity,
                    unitCodes.GetValueOrDefault(explodedLine.Item.UomId, "?"),
                    explodedLine.Item.Category,
                    explodedLine.Item.ScrapPercent,
                    explodedLine.Item.OperationNumber,
                    explodedLine.Item.AlternateGroup,
                    explodedLine.Item.IsCritical,
                    explodedLine.HasChildren,
                    explodedLine.ChildBomId,
                    explodedLine.ChildRevisionCode,
                    explodedLine.Item.ReferenceDesignators,
                    explodedLine.Warning);
            }).ToList(),
            result.Requirements.Select(materialRequirement =>
            {
                var materialInfo = materials.GetValueOrDefault(materialRequirement.MaterialId);
                return new RequirementDto(
                    materialRequirement.MaterialId,
                    materialInfo?.Code ?? "?",
                    materialInfo?.Name ?? "Unknown material",
                    materialInfo?.Type ?? MaterialType.Component,
                    materialInfo?.Status ?? MaterialStatus.Draft,
                    materialRequirement.Quantity,
                    unitCodes.GetValueOrDefault(materialRequirement.UomId, "?"),
                    materialRequirement.IsMadeInHouse,
                    materialRequirement.LowestLevel,
                    materialRequirement.IsCritical);
            }).ToList(),
            result.Warnings);
    }

    public async Task<BomValidationDto> ValidateAsync(
        Guid bomId,
        Guid revisionId,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, cancellationToken);
        var bom = await data.LoadBomAsync(bomId, cancellationToken, tracking: false);
        return await ValidateLoadedAsync(bom, bom.GetRevision(revisionId), cancellationToken);
    }

    /// <summary>Validation and manufacturing-feasibility check of a revision (used before submission).</summary>
    internal async Task<BomValidationDto> ValidateLoadedAsync(
        Bom bom,
        BomRevision revision,
        CancellationToken cancellationToken)
    {
        var product = await Db.Products
            .AsNoTracking()
            .FirstAsync(existingProduct => existingProduct.Id == bom.ProductId, cancellationToken);
        var materialIds = revision.Items
            .Select(bomItem => bomItem.MaterialId)
            .Concat(revision.Items
                .SelectMany(bomItem => bomItem.Substitutes)
                .Select(bomItemSubstitute => bomItemSubstitute.MaterialId));
        var infos = await data.MaterialsAsync(materialIds, cancellationToken);
        var materials = infos.ToDictionary(
            entry => entry.Key,
            entry => new MaterialFacts(entry.Key, entry.Value.Code, entry.Value.Status, entry.Value.BaseUomId));
        var converter = await data.UomConverterAsync(cancellationToken);
        var now = clock.UtcNow;

        var routings = await data
            .RoutingsWithOperations(false)
            .Where(existingRouting => existingRouting.ProductId == bom.ProductId)
            .ToListAsync(cancellationToken);
        var routing = RoutingSelector.Select(
            routings,
            new RoutingSelectionCriteria(bom.ProductId, now, bom.PlantId, ProductVariantId: bom.ProductVariantId));
        var operationNumbers = routing is { } routingValue
            ? routingValue.Revision.Operations.Select(routingOperation => routingOperation.OperationNumber).ToHashSet()
            : null;

        var issues = BomValidator
            .Validate(
                revision,
                new BomValidationContext(materials, product.MaterialId, operationNumbers, converter.FindFactor))
            .ToList();
        if (routing is null && bom.Usage != BomUsage.Engineering)
        {
            issues.Add(new(
                IssueSeverity.Warning,
                null,
                "The product has no released routing for this scope; components cannot be mapped to operations yet."));
        }

        // Multi-level feasibility: the structure must explode without recursion, and made-in-house components need a BOM.
        try
        {
            var resolver = await data.ChildResolverAsync(
                revision.Items,
                bom.Usage,
                bom.PlantId,
                now,
                cancellationToken);
            var explosion = BomExplosion.Explode(
                BomSelector.ToStructure(bom, revision),
                bom.BaseQuantity,
                new ExplosionOptions(now),
                resolver,
                converter.FindFactor);
            issues.AddRange(explosion.Warnings.Select(warning => new ValidationIssue(
                IssueSeverity.Warning,
                null,
                warning)));
            foreach (var item in revision.Items.Where(bomItem => resolver(bomItem.MaterialId) is null
                && bomItem.Category != BomItemCategory.Supplied))
            {
                if (infos.TryGetValue(item.MaterialId, out var info) && info.Type == MaterialType.SemiFinished)
                {
                    issues.Add(new(
                        IssueSeverity.Warning,
                        item.ItemNumber,
                        $"{info.Code} is a semi-finished material but no effective BOM was found for it."));
                }
            }
        }
        catch (MES.Domain.Common.DomainException exception)
        {
            issues.Add(new(IssueSeverity.Error, null, exception.Message));
        }

        var issueDtos = issues
            .OrderByDescending(validationIssue => validationIssue.Severity)
            .ThenBy(validationIssue => validationIssue.ItemNumber)
            .Select(validationIssue => new IssueDto(
                validationIssue.Severity,
                validationIssue.ItemNumber,
                validationIssue.Message))
            .ToList();
        return new BomValidationDto(
            bom.Id,
            revision.Id,
            revision.RevisionCode,
            issueDtos,
            issueDtos.All(issueDto => issueDto.Severity != IssueSeverity.Error),
            routing?.Routing.Code,
            MaterialAvailabilityChecked: false,
            "Material availability against stock is not checked yet: inventory arrives with roadmap Phase 6 (material and warehouse management).");
    }

    public async Task<BomComparisonDto> CompareAsync(
        Guid leftRevisionId,
        Guid rightRevisionId,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, cancellationToken);
        var boms = await data
            .BomsWithItems(false)
            .Where(bom => bom.Revisions.Any(bomRevision => bomRevision.Id == leftRevisionId
                || bomRevision.Id == rightRevisionId))
            .ToListAsync(cancellationToken);
        var left = boms
            .SelectMany(bom => bom.Revisions.Select(bomRevision => (Bom: bom, Revision: bomRevision)))
            .FirstOrDefault(pair => pair.Revision.Id == leftRevisionId);
        var right = boms
            .SelectMany(bom => bom.Revisions.Select(bomRevision => (Bom: bom, Revision: bomRevision)))
            .FirstOrDefault(pair => pair.Revision.Id == rightRevisionId);
        if (left.Revision is null)
        {
            throw new NotFoundException("BOM revision", leftRevisionId);
        }
        if (right.Revision is null)
        {
            throw new NotFoundException("BOM revision", rightRevisionId);
        }

        var differences = BomComparer.Compare(left.Revision.Items, right.Revision.Items);
        var allItems = left.Revision.Items.Concat(right.Revision.Items);
        var materialIds = allItems.SelectMany(
            bomItem => bomItem.Substitutes
                .Select(bomItemSubstitute => bomItemSubstitute.MaterialId)
                .Append(bomItem.MaterialId));
        var materials = await data.MaterialsAsync(materialIds, cancellationToken);
        var unitCodes = await data.UomCodesAsync(cancellationToken);
        string? Readable(string field, string? value)
        {
            if (value is null)
            {
                return null;
            }
            if (field == "Unit" && Guid.TryParse(value, out var unitId))
            {
                return unitCodes.GetValueOrDefault(unitId, value);
            }
            if (field == "Substitutes")
            {
                return string.Join(
                    ", ",
                    value
                        .Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(part => Guid.TryParse(part, out var materialId)
                            && materials.TryGetValue(materialId, out var materialInfo)
                            ? materialInfo.Code
                            : part));
            }
            return value;
        }
        var differenceDtos = new List<DifferenceDto>();
        foreach (var itemDifference in differences)
        {
            var materialInfo = materials.GetValueOrDefault(itemDifference.MaterialId);
            var readableChanges = itemDifference.Changes
                .Select(fieldChange => new FieldChange(
                    fieldChange.Field,
                    Readable(fieldChange.Field, fieldChange.Old),
                    Readable(fieldChange.Field, fieldChange.New)))
                .ToList();
            differenceDtos.Add(new DifferenceDto(
                itemDifference.Kind,
                itemDifference.MaterialId,
                materialInfo?.Code ?? "?",
                materialInfo?.Name ?? "Unknown material",
                itemDifference.OldItemNumber,
                itemDifference.NewItemNumber,
                readableChanges));
        }
        return new BomComparisonDto(
            $"{left.Bom.Name} rev {left.Revision.RevisionCode}",
            $"{right.Bom.Name} rev {right.Revision.RevisionCode}",
            differenceDtos);
    }

    public async Task<IReadOnlyList<WhereUsedDto>> WhereUsedAsync(
        Guid materialId,
        bool multiLevel,
        bool includeHistory,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, cancellationToken);
        if (!await Db.Materials.AnyAsync(material => material.Id == materialId, cancellationToken))
        {
            throw new NotFoundException("Material", materialId);
        }
        var statuses = includeHistory
            ? new[]
            {
                RevisionStatus.Draft,
                RevisionStatus.InReview,
                RevisionStatus.Released,
                RevisionStatus.Superseded,
                RevisionStatus.Obsolete
            }
            : [RevisionStatus.Draft, RevisionStatus.InReview, RevisionStatus.Released];
        var unitCodes = await data.UomCodesAsync(cancellationToken);
        var result = new List<WhereUsedDto>();
        var visited = new HashSet<Guid>();
        var frontier = new List<Guid> { materialId };
        for (var level = 1; level <= (multiLevel ? 15 : 1) && frontier.Count > 0; level++)
        {
            var current = frontier.Where(visited.Add).ToList();
            if (current.Count == 0)
            {
                break;
            }
            var rows = await (from bom in Db.Boms.AsNoTracking()
                              from bomRevision in bom.Revisions
                              from bomItem in bomRevision.Items
                              where statuses.Contains(bomRevision.Status)
                                  && (current.Contains(bomItem.MaterialId)
                                      || bomItem.Substitutes.Any(
                                          bomItemSubstitute => current.Contains(bomItemSubstitute.MaterialId)))
                              join product in Db.Products on bom.ProductId equals product.Id
                              select new
                              {
                                  BomId = bom.Id,
                                  BomName = bom.Name,
                                  bom.Usage,
                                  ProductId = product.Id,
                                  ProductCode = product.Code,
                                  ProductName = product.Name,
                                  ProductMaterialId = product.MaterialId,
                                  RevisionId = bomRevision.Id,
                                  bomRevision.RevisionCode,
                                  bomRevision.Status,
                                  bomItem.ItemNumber,
                                  bomItem.MaterialId,
                                  bomItem.Quantity,
                                  bomItem.UomId,
                                  SubstituteFor = bomItem.Substitutes
                                      .Where(bomItemSubstitute => current.Contains(bomItemSubstitute.MaterialId))
                                      .Select(bomItemSubstitute => (Guid?)bomItemSubstitute.MaterialId)
                                      .FirstOrDefault(),
                              }).ToListAsync(cancellationToken);
            var codes = await data.MaterialsAsync(
                rows.Select(row => row.SubstituteFor ?? row.MaterialId),
                cancellationToken);
            foreach (var row in rows.OrderBy(row => row.ProductCode).ThenBy(row => row.RevisionCode))
            {
                var used = current.Contains(row.MaterialId) ? row.MaterialId : row.SubstituteFor!.Value;
                result.Add(new WhereUsedDto(
                    level,
                    used,
                    codes.GetValueOrDefault(used)?.Code ?? "?",
                    row.BomId,
                    row.BomName,
                    row.Usage,
                    row.ProductId,
                    row.ProductCode,
                    row.ProductName,
                    row.ProductMaterialId,
                    row.RevisionId,
                    row.RevisionCode,
                    row.Status,
                    row.ItemNumber,
                    row.Quantity,
                    unitCodes.GetValueOrDefault(row.UomId, "?"),
                    !current.Contains(row.MaterialId)));
            }
            frontier = rows
                .Where(row => row.ProductMaterialId != null)
                .Select(row => row.ProductMaterialId!.Value)
                .Distinct()
                .ToList();
        }
        return result;
    }

    public async Task<IReadOnlyList<MaterialOptionDto>> SearchMaterialsAsync(
        string? search,
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, cancellationToken);
        var materialQuery = Db.Materials.AsNoTracking().Where(material => material.Status != MaterialStatus.Obsolete);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = QueryExtensions.LikePattern(search);
            materialQuery = materialQuery.Where(material => EF.Functions.Like(material.Code, pattern, "\\")
                || EF.Functions.Like(material.Name.ToUpper(), pattern, "\\"));
        }
        return await (from material in materialQuery
                      join unitOfMeasure in Db.UnitsOfMeasure on material.BaseUomId equals unitOfMeasure.Id
                      orderby material.Code
                      select new MaterialOptionDto(
                          material.Id,
                          material.Code,
                          material.Name,
                          material.Type,
                          material.Status,
                          material.BaseUomId,
                          unitOfMeasure.Code)).Take(Math.Clamp(take, 1, 200)).ToListAsync(cancellationToken);
    }

    // ---- helpers ----------------------------------------------------------------------------------

    private async Task<BomDto> MutateAsync(
        Guid bomId,
        string permission,
        Func<Bom, string?> action,
        CancellationToken cancellationToken)
    {
        await guard.DemandAsync(permission, cancellationToken);
        var bom = await data.LoadBomAsync(bomId, cancellationToken);
        var businessEvent = action(bom);
        if (businessEvent is not null)
        {
            audit.Record(
                AuditAction.BusinessEvent,
                nameof(Bom),
                bom.Id.ToString(),
                $"{bom.Describe()}: {businessEvent}");
        }
        await Db.SaveChangesAsync(cancellationToken);
        return await MapAsync(bom, cancellationToken);
    }

    private async Task<BomRevisionDetailDto> MutateItemsAsync(
        Guid bomId,
        Guid revisionId,
        Action<BomRevision> action,
        CancellationToken cancellationToken,
        bool twoPhase = false)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, cancellationToken);
        var bom = await data.LoadBomAsync(bomId, cancellationToken);
        var revision = bom.GetRevision(revisionId);
        if (twoPhase)
        {
            // Item numbers are unique per revision; renumbering is saved in two steps (one transaction) so that no
            // UPDATE statement sees two lines with the same number.
            await Db.InTransactionAsync(async () =>
            {
                revision.BeginRenumbering();
                await Db.SaveChangesAsync(cancellationToken);
                action(revision);
                await Db.SaveChangesAsync(cancellationToken);
            }, cancellationToken);
        }
        else
        {
            action(revision);
            await Db.SaveChangesAsync(cancellationToken);
        }
        return await MapRevisionAsync(bom, revision, cancellationToken);
    }

    private async Task<BomItemData> ItemDataAsync(BomItemRequest bomItemRequest, CancellationToken cancellationToken)
    {
        var material = await Db.Materials
            .AsNoTracking()
            .FirstOrDefaultAsync(
                existingMaterial => existingMaterial.Id == bomItemRequest.MaterialId,
                cancellationToken)
                       ?? throw new ValidationFailedException(
                           nameof(bomItemRequest.MaterialId),
                           "Select an existing component material.");
        var uomId = bomItemRequest.UomId ?? material.BaseUomId;
        if (!await Db.UnitsOfMeasure.AnyAsync(unitOfMeasure => unitOfMeasure.Id == uomId, cancellationToken))
        {
            throw new ValidationFailedException(nameof(bomItemRequest.UomId), "Unit of measure not found.");
        }
        return new BomItemData(
            bomItemRequest.ItemNumber,
            bomItemRequest.MaterialId,
            bomItemRequest.Quantity,
            uomId,
            bomItemRequest.Category,
            bomItemRequest.ScrapPercent,
            bomItemRequest.IsFixedQuantity,
            bomItemRequest.OperationNumber,
            bomItemRequest.AlternateGroup,
            bomItemRequest.AlternatePriority,
            bomItemRequest.UsageProbabilityPercent,
            bomItemRequest.ReferenceDesignators,
            bomItemRequest.VariantCondition,
            bomItemRequest.ValidFrom,
            bomItemRequest.ValidTo,
            bomItemRequest.IsCritical,
            bomItemRequest.IsBackflushed,
            bomItemRequest.Notes);
    }

    private async Task ValidateHeaderAsync(BomRequest bomRequest, CancellationToken cancellationToken)
    {
        var product = await Db.Products
            .AsNoTracking()
            .Include(existingProduct => existingProduct.Variants)
            .FirstOrDefaultAsync(existingProduct => existingProduct.Id == bomRequest.ProductId, cancellationToken)
                      ?? throw new ValidationFailedException(nameof(bomRequest.ProductId), "Product not found.");
        if (bomRequest.ProductVariantId is { } productVariantId
            && product.Variants.All(productVariant => productVariant.Id != productVariantId))
        {
            throw new ValidationFailedException(
                nameof(bomRequest.ProductVariantId),
                "The variant does not belong to the product.");
        }
        if (bomRequest.PlantId is { } plant
            && !await Db.Plants.AnyAsync(existingPlant => existingPlant.Id == plant, cancellationToken))
        {
            throw new ValidationFailedException(nameof(bomRequest.PlantId), "Plant not found.");
        }
        if (!await Db.UnitsOfMeasure.AnyAsync(
            unitOfMeasure => unitOfMeasure.Id == bomRequest.BaseUomId,
            cancellationToken))
        {
            throw new ValidationFailedException(nameof(bomRequest.BaseUomId), "Unit of measure not found.");
        }
    }

    private async Task EnsureUniqueScopeAsync(Bom bom, CancellationToken cancellationToken)
    {
        if (await Db.Boms.AnyAsync(
            existingBom => existingBom.ProductId == bom.ProductId
                && existingBom.Usage == bom.Usage
                && existingBom.PlantId == bom.PlantId
                && existingBom.ProductVariantId == bom.ProductVariantId
                && existingBom.Alternative == bom.Alternative,
            cancellationToken))
        {
            throw new ConflictException(
                $"A {bom.Usage} BOM with alternative {bom.Alternative} already exists for this product, plant and variant.");
        }
    }

    private async Task<Dictionary<Guid, string>> VariantCodesAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken)
    {
        return ids.Count == 0 ? [] : await Db.Products
            .AsNoTracking()
            .SelectMany(product => product.Variants)
            .Where(productVariant => ids.Contains(productVariant.Id))
            .ToDictionaryAsync(
                productVariant => productVariant.Id,
                productVariant => productVariant.Code,
                cancellationToken);
    }

    private async Task<BomDto> MapAsync(Bom bom, CancellationToken cancellationToken)
    {
        var product = await Db.Products
            .AsNoTracking()
            .Where(existingProduct => existingProduct.Id == bom.ProductId)
            .Select(existingProduct => new { existingProduct.Code, existingProduct.Name, existingProduct.MaterialId })
            .FirstAsync(cancellationToken);
        var plant = bom.PlantId is { } productId ? await Db.Plants
            .AsNoTracking()
            .Where(existingPlant => existingPlant.Id == productId)
            .Select(existingPlant => existingPlant.Code)
            .FirstOrDefaultAsync(cancellationToken) : null;
        var variant = bom.ProductVariantId is { } variantId
            ? (await VariantCodesAsync([variantId], cancellationToken)).GetValueOrDefault(variantId)
            : null;
        var unitOfMeasureCode = await Db.UnitsOfMeasure
            .AsNoTracking()
            .Where(unitOfMeasure => unitOfMeasure.Id == bom.BaseUomId)
            .Select(unitOfMeasure => unitOfMeasure.Code)
            .FirstOrDefaultAsync(cancellationToken) ?? "?";
        var changeOrderNumbers = await data.ChangeOrderNumbersAsync(
            bom.Revisions.Select(bomRevision => bomRevision.ChangeOrderId),
            cancellationToken);
        return new BomDto(
            bom.Id,
            bom.ProductId,
            product.Code,
            product.Name,
            product.MaterialId,
            bom.Usage,
            bom.PlantId,
            plant,
            bom.ProductVariantId,
            variant,
            bom.Alternative,
            bom.Name,
            bom.Description,
            bom.BaseQuantity,
            bom.BaseUomId,
            unitOfMeasureCode,
            bom.YieldPercent,
            bom.IsActive,
            bom.DerivedFromBomId,
            bom.Revisions
                .OrderBy(bomRevision => bomRevision.CreatedAtUtc)
                .ThenBy(bomRevision => bomRevision.RevisionCode)
                .Select(bomRevision => MapRevision(bomRevision, changeOrderNumbers))
                .ToList(),
            bom.Version);
    }

    internal static EngineeringRevisionDto MapRevision(
        ControlledRevision controlledRevision,
        IReadOnlyDictionary<Guid, string> changeOrderNumbers)
    {
        return new(
            controlledRevision.Id,
            controlledRevision.RevisionCode,
            controlledRevision.ChangeDescription,
            controlledRevision.Status,
            controlledRevision.EffectiveFrom,
            controlledRevision.EffectiveTo,
            controlledRevision.SubmittedBy,
            controlledRevision.SubmittedAtUtc,
            controlledRevision.ApprovedBy,
            controlledRevision.ApprovedAtUtc,
            controlledRevision.ReviewComment,
            controlledRevision.ChangeOrderId,
            controlledRevision.ChangeOrderId is { } id ? changeOrderNumbers.GetValueOrDefault(id) : null,
            controlledRevision switch { BomRevision bomRevision => bomRevision.SourceRevisionId, RoutingRevision routingRevision => routingRevision.SourceRevisionId, _ => null },
            controlledRevision switch { BomRevision matchedBomRevision => matchedBomRevision.Items.Count, RoutingRevision matchedRoutingRevision => matchedRoutingRevision.Operations.Count, _ => 0 },
            controlledRevision.CreatedBy,
            controlledRevision.CreatedAtUtc,
            controlledRevision.Version);
    }

    private async Task<BomRevisionDetailDto> MapRevisionAsync(
        Bom bom,
        BomRevision revision,
        CancellationToken cancellationToken)
    {
        var materials = await data.MaterialsAsync(
            revision.Items.SelectMany(bomItem => bomItem.Substitutes
                .Select(bomItemSubstitute => bomItemSubstitute.MaterialId)
                .Append(bomItem.MaterialId)),
            cancellationToken);
        var withBom = await data.MaterialsWithBomAsync(
            revision.Items.Select(bomItem => bomItem.MaterialId),
            cancellationToken);
        var unitCodes = await data.UomCodesAsync(cancellationToken);
        var changeOrderNumbers = await data.ChangeOrderNumbersAsync([revision.ChangeOrderId], cancellationToken);
        var items = revision.Items.OrderBy(bomItem => bomItem.ItemNumber).Select(bomItem =>
        {
            var materialInfo = materials.GetValueOrDefault(bomItem.MaterialId);
            return new BomItemDto(
                bomItem.Id,
                bomItem.ItemNumber,
                bomItem.MaterialId,
                materialInfo?.Code ?? "?",
                materialInfo?.Name ?? "Unknown material",
                materialInfo?.Type ?? MaterialType.Component,
                materialInfo?.Status ?? MaterialStatus.Draft,
                bomItem.Quantity,
                bomItem.UomId,
                unitCodes.GetValueOrDefault(bomItem.UomId, "?"),
                bomItem.Category,
                bomItem.ScrapPercent,
                bomItem.IsFixedQuantity,
                bomItem.OperationNumber,
                bomItem.AlternateGroup,
                bomItem.AlternatePriority,
                bomItem.UsageProbabilityPercent,
                bomItem.ReferenceDesignators,
                bomItem.VariantCondition,
                bomItem.ValidFrom,
                bomItem.ValidTo,
                bomItem.IsCritical,
                bomItem.IsBackflushed,
                bomItem.Notes,
                withBom.Contains(bomItem.MaterialId),
                bomItem.Substitutes.OrderBy(bomItemSubstitute => bomItemSubstitute.Priority).Select(bomItemSubstitute =>
                {
                    var substituteMaterialInfo = materials.GetValueOrDefault(bomItemSubstitute.MaterialId);
                    return new BomSubstituteDto(
                        bomItemSubstitute.Id,
                        bomItemSubstitute.MaterialId,
                        substituteMaterialInfo?.Code ?? "?",
                        substituteMaterialInfo?.Name ?? "Unknown material",
                        bomItemSubstitute.QuantityFactor,
                        bomItemSubstitute.Priority,
                        bomItemSubstitute.Reason,
                        bomItemSubstitute.ValidFrom,
                        bomItemSubstitute.ValidTo);
                }).ToList());
        }).ToList();
        return new BomRevisionDetailDto(bom.Id, MapRevision(revision, changeOrderNumbers), items);
    }
}
