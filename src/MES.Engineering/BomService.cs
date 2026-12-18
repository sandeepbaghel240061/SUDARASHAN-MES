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
    Task<PagedResult<BomSummaryDto>> ListAsync(PageRequest page, Guid? productId = null, BomUsage? usage = null, CancellationToken ct = default);
    Task<BomDto> GetAsync(Guid id, CancellationToken ct = default);
    Task<BomDto> CreateAsync(BomRequest request, CancellationToken ct = default);
    Task<BomDto> UpdateAsync(Guid id, BomRequest request, CancellationToken ct = default);
    Task<BomDto> SetActiveAsync(Guid id, bool active, CancellationToken ct = default);
    Task<BomDto> DeriveManufacturingBomAsync(Guid engineeringBomId, DeriveBomRequest request, CancellationToken ct = default);

    Task<BomRevisionDetailDto> GetRevisionAsync(Guid bomId, Guid revisionId, CancellationToken ct = default);
    Task<BomDto> AddRevisionAsync(Guid bomId, EngineeringRevisionRequest request, CancellationToken ct = default);
    Task<BomDto> EditRevisionAsync(Guid bomId, Guid revisionId, EngineeringRevisionRequest request, CancellationToken ct = default);
    Task<BomDto> SubmitRevisionAsync(Guid bomId, Guid revisionId, CancellationToken ct = default);
    Task<BomDto> ApproveRevisionAsync(Guid bomId, Guid revisionId, EngineeringReviewRequest review, CancellationToken ct = default);
    Task<BomDto> RejectRevisionAsync(Guid bomId, Guid revisionId, EngineeringReviewRequest review, CancellationToken ct = default);
    Task<BomDto> ObsoleteRevisionAsync(Guid bomId, Guid revisionId, CancellationToken ct = default);

    Task<BomRevisionDetailDto> AddItemAsync(Guid bomId, Guid revisionId, BomItemRequest request, CancellationToken ct = default);
    Task<BomRevisionDetailDto> UpdateItemAsync(Guid bomId, Guid revisionId, Guid itemId, BomItemRequest request, CancellationToken ct = default);
    Task<BomRevisionDetailDto> RemoveItemAsync(Guid bomId, Guid revisionId, Guid itemId, CancellationToken ct = default);
    Task<BomRevisionDetailDto> ReorderItemsAsync(Guid bomId, Guid revisionId, ReorderRequest request, CancellationToken ct = default);
    Task<BomRevisionDetailDto> AddSubstituteAsync(Guid bomId, Guid revisionId, Guid itemId, SubstituteRequest request, CancellationToken ct = default);
    Task<BomRevisionDetailDto> RemoveSubstituteAsync(Guid bomId, Guid revisionId, Guid itemId, Guid substituteId, CancellationToken ct = default);

    Task<ExplosionDto> ExplodeAsync(Guid bomId, ExplosionRequest request, CancellationToken ct = default);
    Task<BomValidationDto> ValidateAsync(Guid bomId, Guid revisionId, CancellationToken ct = default);
    Task<BomComparisonDto> CompareAsync(Guid leftRevisionId, Guid rightRevisionId, CancellationToken ct = default);
    Task<IReadOnlyList<WhereUsedDto>> WhereUsedAsync(Guid materialId, bool multiLevel, bool includeHistory, CancellationToken ct = default);
    Task<IReadOnlyList<MaterialOptionDto>> SearchMaterialsAsync(string? search, int take = 50, CancellationToken ct = default);
}

/// <summary>
/// Bill-of-materials management: BOM headers, controlled revisions with approval and segregation of duties,
/// item editing (substitutes, alternates, operation mapping), multi-level explosion with quantity calculation,
/// validation, comparison and where-used analysis.
/// </summary>
internal sealed class BomService(EngineeringData data, IAccessGuard guard, IAuditTrail audit, IClock clock) : IBomService
{
    private IApplicationDbContext Db => data.Db;

    public async Task<PagedResult<BomSummaryDto>> ListAsync(PageRequest page, Guid? productId = null, BomUsage? usage = null, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, ct);
        var q = Db.Boms.AsNoTracking();
        if (productId is { } pid) q = q.Where(b => b.ProductId == pid);
        if (usage is { } u) q = q.Where(b => b.Usage == u);
        if (!page.IncludeInactive) q = q.Where(b => b.IsActive);
        var rows = from b in q
                   join p in Db.Products on b.ProductId equals p.Id
                   join pl in Db.Plants on b.PlantId equals pl.Id into pls
                   from pl in pls.DefaultIfEmpty()
                   select new { b, p.Code, ProductName = p.Name, PlantCode = pl != null ? pl.Code : null };
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            rows = rows.Where(x => EF.Functions.Like(x.Code, pattern, "\\") || EF.Functions.Like(x.b.Name.ToUpper(), pattern, "\\") || EF.Functions.Like(x.ProductName.ToUpper(), pattern, "\\"));
        }
        var total = await rows.CountAsync(ct);
        var pageRows = await rows.OrderBy(x => x.Code).ThenBy(x => x.b.Usage).ThenBy(x => x.b.Alternative)
            .Skip(page.Skip).Take(page.SafePageSize).ToListAsync(ct);
        var ids = pageRows.Select(r => r.b.Id).ToList();
        var revisions = await Db.Boms.AsNoTracking().Where(b => ids.Contains(b.Id)).SelectMany(b => b.Revisions).ToListAsync(ct);
        var variantIds = pageRows.Where(r => r.b.ProductVariantId != null).Select(r => r.b.ProductVariantId!.Value).ToList();
        var variants = await VariantCodesAsync(variantIds, ct);
        var now = clock.UtcNow;
        var items = pageRows.Select(r =>
        {
            var revs = revisions.Where(v => v.BomId == r.b.Id).ToList();
            var effective = RevisionRules.EffectiveAt(revs, now);
            var open = revs.FirstOrDefault(v => v.Status is RevisionStatus.Draft or RevisionStatus.InReview);
            return new BomSummaryDto(r.b.Id, r.b.ProductId, r.Code, r.ProductName, r.b.Usage, r.b.PlantId, r.PlantCode, r.b.ProductVariantId,
                r.b.ProductVariantId is { } v ? variants.GetValueOrDefault(v) : null, r.b.Alternative, r.b.Name, r.b.IsActive, effective?.RevisionCode, open?.RevisionCode, open?.Status);
        }).ToList();
        return new PagedResult<BomSummaryDto>(items, total, page.SafePage, page.SafePageSize);
    }

    public async Task<BomDto> GetAsync(Guid id, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, ct);
        return await MapAsync(await data.LoadBomAsync(id, ct, tracking: false), ct);
    }

    public async Task<BomDto> CreateAsync(BomRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, ct);
        await ValidateHeaderAsync(r, ct);
        var bom = new Bom(r.ProductId, r.Usage, r.PlantId, r.ProductVariantId, r.Alternative, r.Name, r.Description, r.BaseQuantity, r.BaseUomId, r.YieldPercent);
        await EnsureUniqueScopeAsync(bom, ct);
        bom.AddRevision("A", "Initial revision", null, null);
        Db.Boms.Add(bom);
        await Db.SaveChangesAsync(ct);
        return await MapAsync(bom, ct);
    }

    public async Task<BomDto> UpdateAsync(Guid id, BomRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, ct);
        var bom = await data.LoadBomAsync(id, ct);
        if (r.Version is { } v) Db.ExpectVersion(bom, v);
        if (r.ProductId != bom.ProductId || r.Usage != bom.Usage || r.PlantId != bom.PlantId || r.ProductVariantId != bom.ProductVariantId || r.Alternative != bom.Alternative)
            throw new ValidationFailedException(nameof(r.ProductId), "Product, usage, plant, variant and alternative identify the BOM and cannot be changed. Create a new BOM instead.");
        if (!await Db.UnitsOfMeasure.AnyAsync(u => u.Id == r.BaseUomId, ct)) throw new ValidationFailedException(nameof(r.BaseUomId), "Unit of measure not found.");
        if (bom.Revisions.Any(x => x.Status is RevisionStatus.Released or RevisionStatus.Superseded) && (r.BaseQuantity != bom.BaseQuantity || r.BaseUomId != bom.BaseUomId || r.YieldPercent != bom.YieldPercent))
            throw new ConflictException("Base quantity, unit and yield of a BOM with released revisions cannot change, because they scale every released quantity. Create a new BOM or alternative.");
        bom.Update(r.Name, r.Description, r.BaseQuantity, r.BaseUomId, r.YieldPercent);
        await Db.SaveChangesAsync(ct);
        return await MapAsync(bom, ct);
    }

    public async Task<BomDto> SetActiveAsync(Guid id, bool active, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, ct);
        var bom = await data.LoadBomAsync(id, ct);
        if (active) bom.Activate(); else bom.Deactivate();
        await Db.SaveChangesAsync(ct);
        return await MapAsync(bom, ct);
    }

    public async Task<BomDto> DeriveManufacturingBomAsync(Guid engineeringBomId, DeriveBomRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, ct);
        var ebom = await data.LoadBomAsync(engineeringBomId, ct, tracking: false);
        if (ebom.Usage != BomUsage.Engineering) throw new ConflictException("A manufacturing BOM can only be derived from an engineering BOM.");
        var source = r.SourceRevisionId is { } sid ? ebom.GetRevision(sid)
            : ebom.EffectiveRevision(clock.UtcNow) ?? ebom.Revisions.Where(x => x.Status == RevisionStatus.Released).OrderByDescending(x => x.EffectiveFrom).FirstOrDefault()
              ?? throw new ConflictException("The engineering BOM has no released revision to derive from.");
        if (r.PlantId is { } plant && !await Db.Plants.AnyAsync(p => p.Id == plant, ct)) throw new ValidationFailedException(nameof(r.PlantId), "Plant not found.");
        var existing = await Db.Boms.Where(b => b.ProductId == ebom.ProductId && b.Usage == BomUsage.Manufacturing && b.PlantId == r.PlantId && b.ProductVariantId == ebom.ProductVariantId)
            .Select(b => b.Alternative).ToListAsync(ct);
        var alternative = existing.Count == 0 ? 1 : existing.Max() + 1;
        var mbom = new Bom(ebom.ProductId, BomUsage.Manufacturing, r.PlantId, ebom.ProductVariantId, alternative,
            string.IsNullOrWhiteSpace(r.Name) ? $"{ebom.Name} (MBOM)" : r.Name, $"Derived from engineering BOM {ebom.Name} rev {source.RevisionCode}",
            ebom.BaseQuantity, ebom.BaseUomId, ebom.YieldPercent);
        mbom.MarkDerivedFrom(ebom.Id);
        var rev = mbom.AddRevision("A", $"Derived from EBOM {ebom.Name} rev {source.RevisionCode}", null, null);
        foreach (var item in source.Items.OrderBy(i => i.ItemNumber))
        {
            var copy = rev.AddItem(item.ToData());
            foreach (var s in item.Substitutes) copy.AddSubstitute(s.MaterialId, s.QuantityFactor, s.Priority, s.Reason, s.ValidFrom, s.ValidTo);
        }
        Db.Boms.Add(mbom);
        audit.Record(AuditAction.BusinessEvent, nameof(Bom), mbom.Id.ToString(), $"Manufacturing BOM derived from engineering BOM {ebom.Name} rev {source.RevisionCode}");
        await Db.SaveChangesAsync(ct);
        return await MapAsync(mbom, ct);
    }

    // ---- revisions --------------------------------------------------------------------------------

    public async Task<BomRevisionDetailDto> GetRevisionAsync(Guid bomId, Guid revisionId, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, ct);
        var bom = await data.LoadBomAsync(bomId, ct, tracking: false);
        return await MapRevisionAsync(bom, bom.GetRevision(revisionId), ct);
    }

    public Task<BomDto> AddRevisionAsync(Guid bomId, EngineeringRevisionRequest r, CancellationToken ct = default)
        => MutateAsync(bomId, Permissions.Engineering.Manage, bom =>
        {
            var copyFrom = r.CopyFromRevisionId ?? bom.Revisions.Where(x => x.Status != RevisionStatus.Rejected).OrderByDescending(x => x.CreatedAtUtc).Select(x => (Guid?)x.Id).FirstOrDefault();
            var rev = bom.AddRevision(r.RevisionCode, r.ChangeDescription, r.EffectiveFrom, copyFrom);
            return $"Revision {rev.RevisionCode} created";
        }, ct);

    public Task<BomDto> EditRevisionAsync(Guid bomId, Guid revisionId, EngineeringRevisionRequest r, CancellationToken ct = default)
        => MutateAsync(bomId, Permissions.Engineering.Manage, bom => { bom.GetRevision(revisionId).Edit(r.ChangeDescription, r.EffectiveFrom); return null; }, ct);

    public async Task<BomDto> SubmitRevisionAsync(Guid bomId, Guid revisionId, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, ct);
        var bom = await data.LoadBomAsync(bomId, ct);
        var rev = bom.GetRevision(revisionId);
        var validation = await ValidateLoadedAsync(bom, rev, ct);
        if (!validation.CanSubmit)
            throw new ConflictException("The revision has validation errors: " + string.Join(" ", validation.Issues.Where(i => i.Severity == IssueSeverity.Error).Select(i => (i.ItemNumber is null ? "" : $"Item {i.ItemNumber}: ") + i.Message)));
        rev.Submit(guard.ActorName, clock.UtcNow);
        audit.Record(AuditAction.BusinessEvent, nameof(Bom), bom.Id.ToString(), $"{bom.Describe()}: revision {rev.RevisionCode} submitted for review");
        await Db.SaveChangesAsync(ct);
        return await MapAsync(bom, ct);
    }

    public Task<BomDto> ApproveRevisionAsync(Guid bomId, Guid revisionId, EngineeringReviewRequest review, CancellationToken ct = default)
        => MutateAsync(bomId, Permissions.Engineering.Approve, bom =>
        {
            bom.ReleaseRevision(revisionId, guard.ActorName, clock.UtcNow, review.Comment);
            return $"Revision {bom.GetRevision(revisionId).RevisionCode} approved and released";
        }, ct);

    public Task<BomDto> RejectRevisionAsync(Guid bomId, Guid revisionId, EngineeringReviewRequest review, CancellationToken ct = default)
        => MutateAsync(bomId, Permissions.Engineering.Approve, bom =>
        {
            var rev = bom.GetRevision(revisionId);
            rev.Reject(guard.ActorName, clock.UtcNow, review.Comment ?? "");
            return $"Revision {rev.RevisionCode} rejected";
        }, ct);

    public Task<BomDto> ObsoleteRevisionAsync(Guid bomId, Guid revisionId, CancellationToken ct = default)
        => MutateAsync(bomId, Permissions.Engineering.Approve, bom =>
        {
            var rev = bom.GetRevision(revisionId);
            rev.MakeObsolete(clock.UtcNow);
            return $"Revision {rev.RevisionCode} made obsolete";
        }, ct);

    // ---- items ------------------------------------------------------------------------------------

    public async Task<BomRevisionDetailDto> AddItemAsync(Guid bomId, Guid revisionId, BomItemRequest r, CancellationToken ct = default)
    {
        var data2 = await ItemDataAsync(r, ct);
        return await MutateItemsAsync(bomId, revisionId, rev => rev.AddItem(data2), ct);
    }

    public async Task<BomRevisionDetailDto> UpdateItemAsync(Guid bomId, Guid revisionId, Guid itemId, BomItemRequest r, CancellationToken ct = default)
    {
        var data2 = await ItemDataAsync(r, ct);
        return await MutateItemsAsync(bomId, revisionId, rev => rev.UpdateItem(itemId, data2), ct);
    }

    public Task<BomRevisionDetailDto> RemoveItemAsync(Guid bomId, Guid revisionId, Guid itemId, CancellationToken ct = default)
        => MutateItemsAsync(bomId, revisionId, rev => rev.RemoveItem(itemId), ct);

    public Task<BomRevisionDetailDto> ReorderItemsAsync(Guid bomId, Guid revisionId, ReorderRequest r, CancellationToken ct = default)
        => MutateItemsAsync(bomId, revisionId, rev => rev.Reorder(r.ItemIds), ct, twoPhase: true);

    public async Task<BomRevisionDetailDto> AddSubstituteAsync(Guid bomId, Guid revisionId, Guid itemId, SubstituteRequest r, CancellationToken ct = default)
    {
        if (!await Db.Materials.AnyAsync(m => m.Id == r.MaterialId, ct)) throw new ValidationFailedException(nameof(r.MaterialId), "Material not found.");
        return await MutateItemsAsync(bomId, revisionId, rev =>
        {
            rev.EnsureEditable();
            rev.GetItem(itemId).AddSubstitute(r.MaterialId, r.QuantityFactor, r.Priority, r.Reason, r.ValidFrom, r.ValidTo);
        }, ct);
    }

    public Task<BomRevisionDetailDto> RemoveSubstituteAsync(Guid bomId, Guid revisionId, Guid itemId, Guid substituteId, CancellationToken ct = default)
        => MutateItemsAsync(bomId, revisionId, rev =>
        {
            rev.EnsureEditable();
            rev.GetItem(itemId).RemoveSubstitute(substituteId);
        }, ct);

    // ---- analysis ---------------------------------------------------------------------------------

    public async Task<ExplosionDto> ExplodeAsync(Guid bomId, ExplosionRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, ct);
        var bom = await data.LoadBomAsync(bomId, ct, tracking: false);
        var at = r.At ?? clock.UtcNow;
        var revision = r.RevisionId is { } rid ? bom.GetRevision(rid)
            : bom.EffectiveRevision(at) ?? throw new ConflictException($"BOM {bom.Name} has no revision effective at {at:yyyy-MM-dd}. Pick a revision to preview.");
        string? attributes = null;
        if (r.ProductVariantId is { } vid)
        {
            var product = await Db.Products.AsNoTracking().Include(p => p.Variants).FirstAsync(p => p.Id == bom.ProductId, ct);
            attributes = (product.Variants.FirstOrDefault(v => v.Id == vid) ?? throw new ValidationFailedException(nameof(r.ProductVariantId), "Variant not found on this product.")).Attributes ?? "";
        }
        var resolver = await data.ChildResolverAsync(revision.Items, bom.Usage, bom.PlantId, at, ct);
        var converter = await data.UomConverterAsync(ct);
        var result = BomExplosion.Explode(BomSelector.ToStructure(bom, revision), r.Quantity, new ExplosionOptions(at, attributes, r.Alternates), resolver, converter.FindFactor);

        var materials = await data.MaterialsAsync(result.Lines.Select(l => l.Item.MaterialId), ct);
        var uoms = await data.UomCodesAsync(ct);
        var product2 = await Db.Products.AsNoTracking().Where(p => p.Id == bom.ProductId).Select(p => p.Code).FirstAsync(ct);
        return new ExplosionDto(bom.Id, bom.Name, product2, revision.RevisionCode, r.Quantity, uoms.GetValueOrDefault(bom.BaseUomId, "?"), at,
            result.Lines.Select(l =>
            {
                var m = materials.GetValueOrDefault(l.Item.MaterialId);
                return new ExplodedLineDto(l.Level, l.Path, l.ParentPath, l.Item.ItemNumber, l.Item.MaterialId, m?.Code ?? "?", m?.Name ?? "Unknown material", l.RequiredQuantity,
                    uoms.GetValueOrDefault(l.Item.UomId, "?"), l.Item.Category, l.Item.ScrapPercent, l.Item.OperationNumber, l.Item.AlternateGroup, l.Item.IsCritical,
                    l.HasChildren, l.ChildBomId, l.ChildRevisionCode, l.Item.ReferenceDesignators, l.Warning);
            }).ToList(),
            result.Requirements.Select(q =>
            {
                var m = materials.GetValueOrDefault(q.MaterialId);
                return new RequirementDto(q.MaterialId, m?.Code ?? "?", m?.Name ?? "Unknown material", m?.Type ?? MaterialType.Component, m?.Status ?? MaterialStatus.Draft,
                    q.Quantity, uoms.GetValueOrDefault(q.UomId, "?"), q.IsMadeInHouse, q.LowestLevel, q.IsCritical);
            }).ToList(),
            result.Warnings);
    }

    public async Task<BomValidationDto> ValidateAsync(Guid bomId, Guid revisionId, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, ct);
        var bom = await data.LoadBomAsync(bomId, ct, tracking: false);
        return await ValidateLoadedAsync(bom, bom.GetRevision(revisionId), ct);
    }

    /// <summary>Validation and manufacturing-feasibility check of a revision (used before submission).</summary>
    internal async Task<BomValidationDto> ValidateLoadedAsync(Bom bom, BomRevision revision, CancellationToken ct)
    {
        var product = await Db.Products.AsNoTracking().FirstAsync(p => p.Id == bom.ProductId, ct);
        var materialIds = revision.Items.Select(i => i.MaterialId).Concat(revision.Items.SelectMany(i => i.Substitutes).Select(s => s.MaterialId));
        var infos = await data.MaterialsAsync(materialIds, ct);
        var materials = infos.ToDictionary(kv => kv.Key, kv => new MaterialFacts(kv.Key, kv.Value.Code, kv.Value.Status, kv.Value.BaseUomId));
        var converter = await data.UomConverterAsync(ct);
        var now = clock.UtcNow;

        var routings = await data.RoutingsWithOperations(false).Where(x => x.ProductId == bom.ProductId).ToListAsync(ct);
        var routing = RoutingSelector.Select(routings, new RoutingSelectionCriteria(bom.ProductId, now, bom.PlantId, ProductVariantId: bom.ProductVariantId));
        var opNumbers = routing is { } rr ? rr.Revision.Operations.Select(o => o.OperationNumber).ToHashSet() : null;

        var issues = BomValidator.Validate(revision, new BomValidationContext(materials, product.MaterialId, opNumbers, converter.FindFactor)).ToList();
        if (routing is null && bom.Usage != BomUsage.Engineering)
            issues.Add(new(IssueSeverity.Warning, null, "The product has no released routing for this scope; components cannot be mapped to operations yet."));

        // Multi-level feasibility: the structure must explode without recursion, and made-in-house components need a BOM.
        try
        {
            var resolver = await data.ChildResolverAsync(revision.Items, bom.Usage, bom.PlantId, now, ct);
            var explosion = BomExplosion.Explode(BomSelector.ToStructure(bom, revision), bom.BaseQuantity, new ExplosionOptions(now), resolver, converter.FindFactor);
            issues.AddRange(explosion.Warnings.Select(w => new ValidationIssue(IssueSeverity.Warning, null, w)));
            foreach (var item in revision.Items.Where(i => resolver(i.MaterialId) is null && i.Category != BomItemCategory.Supplied))
            {
                if (infos.TryGetValue(item.MaterialId, out var info) && info.Type == MaterialType.SemiFinished)
                    issues.Add(new(IssueSeverity.Warning, item.ItemNumber, $"{info.Code} is a semi-finished material but no effective BOM was found for it."));
            }
        }
        catch (MES.Domain.Common.DomainException ex)
        {
            issues.Add(new(IssueSeverity.Error, null, ex.Message));
        }

        var dto = issues.OrderByDescending(i => i.Severity).ThenBy(i => i.ItemNumber).Select(i => new IssueDto(i.Severity, i.ItemNumber, i.Message)).ToList();
        return new BomValidationDto(bom.Id, revision.Id, revision.RevisionCode, dto, dto.All(i => i.Severity != IssueSeverity.Error), routing?.Routing.Code,
            MaterialAvailabilityChecked: false,
            "Material availability against stock is not checked yet: inventory arrives with roadmap Phase 6 (material and warehouse management).");
    }

    public async Task<BomComparisonDto> CompareAsync(Guid leftRevisionId, Guid rightRevisionId, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, ct);
        var boms = await data.BomsWithItems(false).Where(b => b.Revisions.Any(r => r.Id == leftRevisionId || r.Id == rightRevisionId)).ToListAsync(ct);
        var left = boms.SelectMany(b => b.Revisions.Select(r => (b, r))).FirstOrDefault(x => x.r.Id == leftRevisionId);
        var right = boms.SelectMany(b => b.Revisions.Select(r => (b, r))).FirstOrDefault(x => x.r.Id == rightRevisionId);
        if (left.r is null) throw new NotFoundException("BOM revision", leftRevisionId);
        if (right.r is null) throw new NotFoundException("BOM revision", rightRevisionId);

        var diffs = BomComparer.Compare(left.r.Items, right.r.Items);
        var materials = await data.MaterialsAsync(left.r.Items.Concat(right.r.Items).SelectMany(i => i.Substitutes.Select(s => s.MaterialId).Append(i.MaterialId)), ct);
        var uoms = await data.UomCodesAsync(ct);
        string? Readable(string field, string? value)
        {
            if (value is null) return null;
            if (field == "Unit" && Guid.TryParse(value, out var u)) return uoms.GetValueOrDefault(u, value);
            if (field == "Substitutes")
                return string.Join(", ", value.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(v => Guid.TryParse(v, out var g) && materials.TryGetValue(g, out var m) ? m.Code : v));
            return value;
        }
        return new BomComparisonDto($"{left.b.Name} rev {left.r.RevisionCode}", $"{right.b.Name} rev {right.r.RevisionCode}",
            diffs.Select(d =>
            {
                var m = materials.GetValueOrDefault(d.MaterialId);
                return new DifferenceDto(d.Kind, d.MaterialId, m?.Code ?? "?", m?.Name ?? "Unknown material", d.OldItemNumber, d.NewItemNumber,
                    d.Changes.Select(c => new FieldChange(c.Field, Readable(c.Field, c.Old), Readable(c.Field, c.New))).ToList());
            }).ToList());
    }

    public async Task<IReadOnlyList<WhereUsedDto>> WhereUsedAsync(Guid materialId, bool multiLevel, bool includeHistory, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, ct);
        if (!await Db.Materials.AnyAsync(m => m.Id == materialId, ct)) throw new NotFoundException("Material", materialId);
        var statuses = includeHistory
            ? new[] { RevisionStatus.Draft, RevisionStatus.InReview, RevisionStatus.Released, RevisionStatus.Superseded, RevisionStatus.Obsolete }
            : [RevisionStatus.Draft, RevisionStatus.InReview, RevisionStatus.Released];
        var uoms = await data.UomCodesAsync(ct);
        var result = new List<WhereUsedDto>();
        var visited = new HashSet<Guid>();
        var frontier = new List<Guid> { materialId };
        for (var level = 1; level <= (multiLevel ? 15 : 1) && frontier.Count > 0; level++)
        {
            var current = frontier.Where(visited.Add).ToList();
            if (current.Count == 0) break;
            var rows = await (from b in Db.Boms.AsNoTracking()
                              from r in b.Revisions
                              from i in r.Items
                              where statuses.Contains(r.Status) && (current.Contains(i.MaterialId) || i.Substitutes.Any(s => current.Contains(s.MaterialId)))
                              join p in Db.Products on b.ProductId equals p.Id
                              select new
                              {
                                  BomId = b.Id, BomName = b.Name, b.Usage, ProductId = p.Id, ProductCode = p.Code, ProductName = p.Name, ProductMaterialId = p.MaterialId,
                                  RevisionId = r.Id, r.RevisionCode, r.Status, i.ItemNumber, i.MaterialId, i.Quantity, i.UomId,
                                  SubstituteFor = i.Substitutes.Where(s => current.Contains(s.MaterialId)).Select(s => (Guid?)s.MaterialId).FirstOrDefault(),
                              }).ToListAsync(ct);
            var codes = await data.MaterialsAsync(rows.Select(x => x.SubstituteFor ?? x.MaterialId), ct);
            foreach (var x in rows.OrderBy(x => x.ProductCode).ThenBy(x => x.RevisionCode))
            {
                var used = current.Contains(x.MaterialId) ? x.MaterialId : x.SubstituteFor!.Value;
                result.Add(new WhereUsedDto(level, used, codes.GetValueOrDefault(used)?.Code ?? "?", x.BomId, x.BomName, x.Usage, x.ProductId, x.ProductCode, x.ProductName,
                    x.ProductMaterialId, x.RevisionId, x.RevisionCode, x.Status, x.ItemNumber, x.Quantity, uoms.GetValueOrDefault(x.UomId, "?"), !current.Contains(x.MaterialId)));
            }
            frontier = rows.Where(x => x.ProductMaterialId != null).Select(x => x.ProductMaterialId!.Value).Distinct().ToList();
        }
        return result;
    }

    public async Task<IReadOnlyList<MaterialOptionDto>> SearchMaterialsAsync(string? search, int take = 50, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, ct);
        var q = Db.Materials.AsNoTracking().Where(m => m.Status != MaterialStatus.Obsolete);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = QueryExtensions.LikePattern(search);
            q = q.Where(m => EF.Functions.Like(m.Code, pattern, "\\") || EF.Functions.Like(m.Name.ToUpper(), pattern, "\\"));
        }
        return await (from m in q
                      join u in Db.UnitsOfMeasure on m.BaseUomId equals u.Id
                      orderby m.Code
                      select new MaterialOptionDto(m.Id, m.Code, m.Name, m.Type, m.Status, m.BaseUomId, u.Code)).Take(Math.Clamp(take, 1, 200)).ToListAsync(ct);
    }

    // ---- helpers ----------------------------------------------------------------------------------

    private async Task<BomDto> MutateAsync(Guid bomId, string permission, Func<Bom, string?> action, CancellationToken ct)
    {
        await guard.DemandAsync(permission, ct);
        var bom = await data.LoadBomAsync(bomId, ct);
        var businessEvent = action(bom);
        if (businessEvent is not null) audit.Record(AuditAction.BusinessEvent, nameof(Bom), bom.Id.ToString(), $"{bom.Describe()}: {businessEvent}");
        await Db.SaveChangesAsync(ct);
        return await MapAsync(bom, ct);
    }

    private async Task<BomRevisionDetailDto> MutateItemsAsync(Guid bomId, Guid revisionId, Action<BomRevision> action, CancellationToken ct, bool twoPhase = false)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, ct);
        var bom = await data.LoadBomAsync(bomId, ct);
        var rev = bom.GetRevision(revisionId);
        if (twoPhase)
        {
            // Item numbers are unique per revision; renumbering is saved in two steps (one transaction) so that no
            // UPDATE statement sees two lines with the same number.
            await Db.InTransactionAsync(async () =>
            {
                rev.BeginRenumbering();
                await Db.SaveChangesAsync(ct);
                action(rev);
                await Db.SaveChangesAsync(ct);
            }, ct);
        }
        else
        {
            action(rev);
            await Db.SaveChangesAsync(ct);
        }
        return await MapRevisionAsync(bom, rev, ct);
    }

    private async Task<BomItemData> ItemDataAsync(BomItemRequest r, CancellationToken ct)
    {
        var material = await Db.Materials.AsNoTracking().FirstOrDefaultAsync(m => m.Id == r.MaterialId, ct)
                       ?? throw new ValidationFailedException(nameof(r.MaterialId), "Select an existing component material.");
        var uomId = r.UomId ?? material.BaseUomId;
        if (!await Db.UnitsOfMeasure.AnyAsync(u => u.Id == uomId, ct)) throw new ValidationFailedException(nameof(r.UomId), "Unit of measure not found.");
        return new BomItemData(r.ItemNumber, r.MaterialId, r.Quantity, uomId, r.Category, r.ScrapPercent, r.IsFixedQuantity, r.OperationNumber, r.AlternateGroup,
            r.AlternatePriority, r.UsageProbabilityPercent, r.ReferenceDesignators, r.VariantCondition, r.ValidFrom, r.ValidTo, r.IsCritical, r.IsBackflushed, r.Notes);
    }

    private async Task ValidateHeaderAsync(BomRequest r, CancellationToken ct)
    {
        var product = await Db.Products.AsNoTracking().Include(p => p.Variants).FirstOrDefaultAsync(p => p.Id == r.ProductId, ct)
                      ?? throw new ValidationFailedException(nameof(r.ProductId), "Product not found.");
        if (r.ProductVariantId is { } v && product.Variants.All(x => x.Id != v)) throw new ValidationFailedException(nameof(r.ProductVariantId), "The variant does not belong to the product.");
        if (r.PlantId is { } plant && !await Db.Plants.AnyAsync(p => p.Id == plant, ct)) throw new ValidationFailedException(nameof(r.PlantId), "Plant not found.");
        if (!await Db.UnitsOfMeasure.AnyAsync(u => u.Id == r.BaseUomId, ct)) throw new ValidationFailedException(nameof(r.BaseUomId), "Unit of measure not found.");
    }

    private async Task EnsureUniqueScopeAsync(Bom bom, CancellationToken ct)
    {
        if (await Db.Boms.AnyAsync(b => b.ProductId == bom.ProductId && b.Usage == bom.Usage && b.PlantId == bom.PlantId && b.ProductVariantId == bom.ProductVariantId && b.Alternative == bom.Alternative, ct))
            throw new ConflictException($"A {bom.Usage} BOM with alternative {bom.Alternative} already exists for this product, plant and variant.");
    }

    private async Task<Dictionary<Guid, string>> VariantCodesAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct)
        => ids.Count == 0 ? [] : await Db.Products.AsNoTracking().SelectMany(p => p.Variants).Where(v => ids.Contains(v.Id)).ToDictionaryAsync(v => v.Id, v => v.Code, ct);

    private async Task<BomDto> MapAsync(Bom b, CancellationToken ct)
    {
        var product = await Db.Products.AsNoTracking().Where(p => p.Id == b.ProductId).Select(p => new { p.Code, p.Name, p.MaterialId }).FirstAsync(ct);
        var plant = b.PlantId is { } pid ? await Db.Plants.AsNoTracking().Where(p => p.Id == pid).Select(p => p.Code).FirstOrDefaultAsync(ct) : null;
        var variant = b.ProductVariantId is { } vid ? (await VariantCodesAsync([vid], ct)).GetValueOrDefault(vid) : null;
        var uom = await Db.UnitsOfMeasure.AsNoTracking().Where(u => u.Id == b.BaseUomId).Select(u => u.Code).FirstOrDefaultAsync(ct) ?? "?";
        var ecos = await data.ChangeOrderNumbersAsync(b.Revisions.Select(r => r.ChangeOrderId), ct);
        return new BomDto(b.Id, b.ProductId, product.Code, product.Name, product.MaterialId, b.Usage, b.PlantId, plant, b.ProductVariantId, variant, b.Alternative, b.Name,
            b.Description, b.BaseQuantity, b.BaseUomId, uom, b.YieldPercent, b.IsActive, b.DerivedFromBomId,
            b.Revisions.OrderBy(r => r.CreatedAtUtc).ThenBy(r => r.RevisionCode).Select(r => MapRevision(r, ecos)).ToList(), b.Version);
    }

    internal static EngineeringRevisionDto MapRevision(ControlledRevision r, IReadOnlyDictionary<Guid, string> ecos) => new(
        r.Id, r.RevisionCode, r.ChangeDescription, r.Status, r.EffectiveFrom, r.EffectiveTo, r.SubmittedBy, r.SubmittedAtUtc, r.ApprovedBy, r.ApprovedAtUtc, r.ReviewComment,
        r.ChangeOrderId, r.ChangeOrderId is { } id ? ecos.GetValueOrDefault(id) : null,
        r switch { BomRevision b => b.SourceRevisionId, RoutingRevision x => x.SourceRevisionId, _ => null },
        r switch { BomRevision b => b.Items.Count, RoutingRevision x => x.Operations.Count, _ => 0 },
        r.CreatedBy, r.CreatedAtUtc, r.Version);

    private async Task<BomRevisionDetailDto> MapRevisionAsync(Bom bom, BomRevision rev, CancellationToken ct)
    {
        var materials = await data.MaterialsAsync(rev.Items.SelectMany(i => i.Substitutes.Select(s => s.MaterialId).Append(i.MaterialId)), ct);
        var withBom = await data.MaterialsWithBomAsync(rev.Items.Select(i => i.MaterialId), ct);
        var uoms = await data.UomCodesAsync(ct);
        var ecos = await data.ChangeOrderNumbersAsync([rev.ChangeOrderId], ct);
        var items = rev.Items.OrderBy(i => i.ItemNumber).Select(i =>
        {
            var m = materials.GetValueOrDefault(i.MaterialId);
            return new BomItemDto(i.Id, i.ItemNumber, i.MaterialId, m?.Code ?? "?", m?.Name ?? "Unknown material", m?.Type ?? MaterialType.Component, m?.Status ?? MaterialStatus.Draft,
                i.Quantity, i.UomId, uoms.GetValueOrDefault(i.UomId, "?"), i.Category, i.ScrapPercent, i.IsFixedQuantity, i.OperationNumber, i.AlternateGroup, i.AlternatePriority,
                i.UsageProbabilityPercent, i.ReferenceDesignators, i.VariantCondition, i.ValidFrom, i.ValidTo, i.IsCritical, i.IsBackflushed, i.Notes, withBom.Contains(i.MaterialId),
                i.Substitutes.OrderBy(s => s.Priority).Select(s =>
                {
                    var sm = materials.GetValueOrDefault(s.MaterialId);
                    return new BomSubstituteDto(s.Id, s.MaterialId, sm?.Code ?? "?", sm?.Name ?? "Unknown material", s.QuantityFactor, s.Priority, s.Reason, s.ValidFrom, s.ValidTo);
                }).ToList());
        }).ToList();
        return new BomRevisionDetailDto(bom.Id, MapRevision(rev, ecos), items);
    }
}
