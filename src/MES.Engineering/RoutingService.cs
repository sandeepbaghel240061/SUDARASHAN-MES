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

public interface IRoutingService
{
    Task<PagedResult<RoutingSummaryDto>> ListAsync(PageRequest page, Guid? productId = null, CancellationToken ct = default);
    Task<RoutingDto> GetAsync(Guid id, CancellationToken ct = default);
    Task<RoutingDto> CreateAsync(RoutingRequest request, CancellationToken ct = default);
    Task<RoutingDto> UpdateAsync(Guid id, RoutingRequest request, CancellationToken ct = default);
    Task<RoutingDto> SetActiveAsync(Guid id, bool active, CancellationToken ct = default);

    Task<RoutingRevisionDetailDto> GetRevisionAsync(Guid routingId, Guid revisionId, CancellationToken ct = default);
    Task<RoutingDto> AddRevisionAsync(Guid routingId, EngineeringRevisionRequest request, CancellationToken ct = default);
    Task<RoutingDto> EditRevisionAsync(Guid routingId, Guid revisionId, EngineeringRevisionRequest request, CancellationToken ct = default);
    Task<RoutingDto> SubmitRevisionAsync(Guid routingId, Guid revisionId, CancellationToken ct = default);
    Task<RoutingDto> ApproveRevisionAsync(Guid routingId, Guid revisionId, EngineeringReviewRequest review, CancellationToken ct = default);
    Task<RoutingDto> RejectRevisionAsync(Guid routingId, Guid revisionId, EngineeringReviewRequest review, CancellationToken ct = default);
    Task<RoutingDto> ObsoleteRevisionAsync(Guid routingId, Guid revisionId, CancellationToken ct = default);

    Task<RoutingRevisionDetailDto> AddOperationAsync(Guid routingId, Guid revisionId, RoutingOperationRequest request, CancellationToken ct = default);
    Task<RoutingRevisionDetailDto> UpdateOperationAsync(Guid routingId, Guid revisionId, Guid operationId, RoutingOperationRequest request, CancellationToken ct = default);
    Task<RoutingRevisionDetailDto> RemoveOperationAsync(Guid routingId, Guid revisionId, Guid operationId, CancellationToken ct = default);
    Task<RoutingRevisionDetailDto> AddLinkAsync(Guid routingId, Guid revisionId, LinkRequest request, CancellationToken ct = default);
    Task<RoutingRevisionDetailDto> RemoveLinkAsync(Guid routingId, Guid revisionId, Guid linkId, CancellationToken ct = default);
    Task<RoutingRevisionDetailDto> AddToolAsync(Guid routingId, Guid revisionId, Guid operationId, ToolRequirementRequest request, CancellationToken ct = default);
    Task<RoutingRevisionDetailDto> RemoveToolAsync(Guid routingId, Guid revisionId, Guid operationId, Guid requirementId, CancellationToken ct = default);
    Task<RoutingRevisionDetailDto> AddCheckpointAsync(Guid routingId, Guid revisionId, Guid operationId, CheckpointRequest request, CancellationToken ct = default);
    Task<RoutingRevisionDetailDto> RemoveCheckpointAsync(Guid routingId, Guid revisionId, Guid operationId, Guid checkpointId, CancellationToken ct = default);

    Task<RoutingScheduleDto> ScheduleAsync(Guid routingId, Guid revisionId, decimal quantity, CancellationToken ct = default);
    Task<RoutingSelectionDto> SelectAsync(RoutingSelectionRequest request, CancellationToken ct = default);
}

/// <summary>
/// Routing management: routings scoped to product, plant, line, work center, variant and lot size; controlled
/// revisions; operations with work-center, machine, resource, labour, tool and quality-checkpoint requirements;
/// precedence links for parallel operations; lead-time calculation; and conditional routing selection.
/// </summary>
internal sealed class RoutingService(EngineeringData data, IAccessGuard guard, IAuditTrail audit, IClock clock) : IRoutingService
{
    private IApplicationDbContext Db => data.Db;

    public async Task<PagedResult<RoutingSummaryDto>> ListAsync(PageRequest page, Guid? productId = null, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, ct);
        var q = Db.Routings.AsNoTracking();
        if (productId is { } pid) q = q.Where(r => r.ProductId == pid);
        if (!page.IncludeInactive) q = q.Where(r => r.IsActive);
        var rows = from r in q
                   join p in Db.Products on r.ProductId equals p.Id
                   join pl in Db.Plants on r.PlantId equals pl.Id into pls from pl in pls.DefaultIfEmpty()
                   join ln in Db.ProductionLines on r.ProductionLineId equals ln.Id into lns from ln in lns.DefaultIfEmpty()
                   join wc in Db.WorkCenters on r.WorkCenterId equals wc.Id into wcs from wc in wcs.DefaultIfEmpty()
                   select new { r, ProductCode = p.Code, ProductName = p.Name, PlantCode = pl != null ? pl.Code : null, LineCode = ln != null ? ln.Code : null, WcCode = wc != null ? wc.Code : null };
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            rows = rows.Where(x => EF.Functions.Like(x.r.Code, pattern, "\\") || EF.Functions.Like(x.ProductCode, pattern, "\\") || EF.Functions.Like(x.r.Name.ToUpper(), pattern, "\\"));
        }
        var total = await rows.CountAsync(ct);
        var pageRows = await rows.OrderBy(x => x.r.Code).Skip(page.Skip).Take(page.SafePageSize).ToListAsync(ct);
        var ids = pageRows.Select(x => x.r.Id).ToList();
        var revisions = await Db.Routings.AsNoTracking().Where(r => ids.Contains(r.Id)).SelectMany(r => r.Revisions).ToListAsync(ct);
        var variantIds = pageRows.Where(x => x.r.ProductVariantId != null).Select(x => x.r.ProductVariantId!.Value).ToList();
        var variants = variantIds.Count == 0 ? [] : await Db.Products.AsNoTracking().SelectMany(p => p.Variants).Where(v => variantIds.Contains(v.Id)).ToDictionaryAsync(v => v.Id, v => v.Code, ct);
        var now = clock.UtcNow;
        return new PagedResult<RoutingSummaryDto>(pageRows.Select(x =>
        {
            var revs = revisions.Where(v => v.RoutingId == x.r.Id).ToList();
            var open = revs.FirstOrDefault(v => v.Status is RevisionStatus.Draft or RevisionStatus.InReview);
            return new RoutingSummaryDto(x.r.Id, x.r.Code, x.r.Name, x.r.ProductId, x.ProductCode, x.r.Type, x.r.Alternative, x.PlantCode, x.LineCode, x.WcCode,
                x.r.ProductVariantId is { } v ? variants.GetValueOrDefault(v) : null, x.r.IsActive, RevisionRules.EffectiveAt(revs, now)?.RevisionCode, open?.RevisionCode, open?.Status);
        }).ToList(), total, page.SafePage, page.SafePageSize);
    }

    public async Task<RoutingDto> GetAsync(Guid id, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, ct);
        return await MapAsync(await data.LoadRoutingAsync(id, ct, tracking: false), ct);
    }

    public async Task<RoutingDto> CreateAsync(RoutingRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, ct);
        await ValidateScopeAsync(r, ct);
        var routing = new Routing(r.Code, r.ProductId, r.Type, r.Alternative, r.Name, r.Description, ScopeOf(r));
        if (await Db.Routings.AnyAsync(x => x.Code == routing.Code, ct)) throw new ConflictException($"Routing {routing.Code} already exists.");
        routing.AddRevision("A", "Initial revision", null, null);
        Db.Routings.Add(routing);
        await Db.SaveChangesAsync(ct);
        return await MapAsync(routing, ct);
    }

    public async Task<RoutingDto> UpdateAsync(Guid id, RoutingRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, ct);
        var routing = await data.LoadRoutingAsync(id, ct);
        if (r.Version is { } v) Db.ExpectVersion(routing, v);
        if (r.ProductId != routing.ProductId || r.Type != routing.Type)
            throw new ValidationFailedException(nameof(r.ProductId), "The product and type of a routing cannot be changed. Create a new routing instead.");
        await ValidateScopeAsync(r, ct);
        routing.Update(r.Name, r.Description, r.Alternative, ScopeOf(r));
        await Db.SaveChangesAsync(ct);
        return await MapAsync(routing, ct);
    }

    public async Task<RoutingDto> SetActiveAsync(Guid id, bool active, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, ct);
        var routing = await data.LoadRoutingAsync(id, ct);
        if (active) routing.Activate(); else routing.Deactivate();
        await Db.SaveChangesAsync(ct);
        return await MapAsync(routing, ct);
    }

    // ---- revisions --------------------------------------------------------------------------------

    public async Task<RoutingRevisionDetailDto> GetRevisionAsync(Guid routingId, Guid revisionId, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, ct);
        var routing = await data.LoadRoutingAsync(routingId, ct, tracking: false);
        return await MapRevisionAsync(routing, routing.GetRevision(revisionId), ct);
    }

    public Task<RoutingDto> AddRevisionAsync(Guid routingId, EngineeringRevisionRequest r, CancellationToken ct = default)
        => MutateAsync(routingId, Permissions.Engineering.Manage, routing =>
        {
            var copyFrom = r.CopyFromRevisionId ?? routing.Revisions.Where(x => x.Status != RevisionStatus.Rejected).OrderByDescending(x => x.CreatedAtUtc).Select(x => (Guid?)x.Id).FirstOrDefault();
            var rev = routing.AddRevision(r.RevisionCode, r.ChangeDescription, r.EffectiveFrom, copyFrom);
            return $"Revision {rev.RevisionCode} created";
        }, ct);

    public Task<RoutingDto> EditRevisionAsync(Guid routingId, Guid revisionId, EngineeringRevisionRequest r, CancellationToken ct = default)
        => MutateAsync(routingId, Permissions.Engineering.Manage, routing => { routing.GetRevision(revisionId).Edit(r.ChangeDescription, r.EffectiveFrom); return null; }, ct);

    public Task<RoutingDto> SubmitRevisionAsync(Guid routingId, Guid revisionId, CancellationToken ct = default)
        => MutateAsync(routingId, Permissions.Engineering.Manage, routing =>
        {
            var rev = routing.GetRevision(revisionId);
            var errors = RoutingNetwork.Validate(rev).Where(i => i.Severity == IssueSeverity.Error).ToList();
            if (errors.Count > 0) throw new ConflictException("The revision has validation errors: " + string.Join(" ", errors.Select(e => e.Message)));
            rev.Submit(guard.ActorName, clock.UtcNow);
            return $"Revision {rev.RevisionCode} submitted for review";
        }, ct);

    public Task<RoutingDto> ApproveRevisionAsync(Guid routingId, Guid revisionId, EngineeringReviewRequest review, CancellationToken ct = default)
        => MutateAsync(routingId, Permissions.Engineering.Approve, routing =>
        {
            routing.ReleaseRevision(revisionId, guard.ActorName, clock.UtcNow, review.Comment);
            return $"Revision {routing.GetRevision(revisionId).RevisionCode} approved and released";
        }, ct);

    public Task<RoutingDto> RejectRevisionAsync(Guid routingId, Guid revisionId, EngineeringReviewRequest review, CancellationToken ct = default)
        => MutateAsync(routingId, Permissions.Engineering.Approve, routing =>
        {
            var rev = routing.GetRevision(revisionId);
            rev.Reject(guard.ActorName, clock.UtcNow, review.Comment ?? "");
            return $"Revision {rev.RevisionCode} rejected";
        }, ct);

    public Task<RoutingDto> ObsoleteRevisionAsync(Guid routingId, Guid revisionId, CancellationToken ct = default)
        => MutateAsync(routingId, Permissions.Engineering.Approve, routing =>
        {
            var rev = routing.GetRevision(revisionId);
            rev.MakeObsolete(clock.UtcNow);
            return $"Revision {rev.RevisionCode} made obsolete";
        }, ct);

    // ---- operations -------------------------------------------------------------------------------

    public async Task<RoutingRevisionDetailDto> AddOperationAsync(Guid routingId, Guid revisionId, RoutingOperationRequest r, CancellationToken ct = default)
    {
        var d = await OperationDataAsync(r, ct);
        return await MutateRevisionAsync(routingId, revisionId, rev => rev.AddOperation(d), ct);
    }

    public async Task<RoutingRevisionDetailDto> UpdateOperationAsync(Guid routingId, Guid revisionId, Guid operationId, RoutingOperationRequest r, CancellationToken ct = default)
    {
        var d = await OperationDataAsync(r, ct);
        return await MutateRevisionAsync(routingId, revisionId, rev => rev.UpdateOperation(operationId, d), ct);
    }

    public Task<RoutingRevisionDetailDto> RemoveOperationAsync(Guid routingId, Guid revisionId, Guid operationId, CancellationToken ct = default)
        => MutateRevisionAsync(routingId, revisionId, rev => rev.RemoveOperation(operationId), ct);

    public Task<RoutingRevisionDetailDto> AddLinkAsync(Guid routingId, Guid revisionId, LinkRequest r, CancellationToken ct = default)
        => MutateRevisionAsync(routingId, revisionId, rev => rev.AddLink(r.PredecessorNumber, r.SuccessorNumber), ct);

    public Task<RoutingRevisionDetailDto> RemoveLinkAsync(Guid routingId, Guid revisionId, Guid linkId, CancellationToken ct = default)
        => MutateRevisionAsync(routingId, revisionId, rev => rev.RemoveLink(linkId), ct);

    public async Task<RoutingRevisionDetailDto> AddToolAsync(Guid routingId, Guid revisionId, Guid operationId, ToolRequirementRequest r, CancellationToken ct = default)
    {
        if (r.ToolId is { } t && !await Db.Tools.AnyAsync(x => x.Id == t, ct)) throw new ValidationFailedException(nameof(r.ToolId), "Tool not found.");
        return await MutateRevisionAsync(routingId, revisionId, rev => { rev.EnsureEditable(); rev.GetOperation(operationId).AddTool(r.ToolId, r.ToolType, r.Quantity, r.Notes); }, ct);
    }

    public Task<RoutingRevisionDetailDto> RemoveToolAsync(Guid routingId, Guid revisionId, Guid operationId, Guid requirementId, CancellationToken ct = default)
        => MutateRevisionAsync(routingId, revisionId, rev => { rev.EnsureEditable(); rev.GetOperation(operationId).RemoveTool(requirementId); }, ct);

    public async Task<RoutingRevisionDetailDto> AddCheckpointAsync(Guid routingId, Guid revisionId, Guid operationId, CheckpointRequest r, CancellationToken ct = default)
    {
        if (r.UomId is { } u && !await Db.UnitsOfMeasure.AnyAsync(x => x.Id == u, ct)) throw new ValidationFailedException(nameof(r.UomId), "Unit of measure not found.");
        var d = new QualityCheckpointData(r.Sequence, r.Characteristic, r.Type, r.NominalValue, r.LowerLimit, r.UpperLimit, r.UomId, r.SamplingRule, r.IsMandatory, r.BlocksCompletion, r.Instructions);
        return await MutateRevisionAsync(routingId, revisionId, rev => { rev.EnsureEditable(); rev.GetOperation(operationId).AddCheckpoint(d); }, ct);
    }

    public Task<RoutingRevisionDetailDto> RemoveCheckpointAsync(Guid routingId, Guid revisionId, Guid operationId, Guid checkpointId, CancellationToken ct = default)
        => MutateRevisionAsync(routingId, revisionId, rev => { rev.EnsureEditable(); rev.GetOperation(operationId).RemoveCheckpoint(checkpointId); }, ct);

    // ---- analysis ---------------------------------------------------------------------------------

    public async Task<RoutingScheduleDto> ScheduleAsync(Guid routingId, Guid revisionId, decimal quantity, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, ct);
        var routing = await data.LoadRoutingAsync(routingId, ct, tracking: false);
        var s = RoutingNetwork.Schedule(routing.GetRevision(revisionId), quantity);
        return new RoutingScheduleDto(routing.Id, revisionId, s.Quantity, s.LeadTimeSeconds, s.TotalWorkSeconds, s.LaborSeconds, s.BottleneckCycleSecondsPerUnit, s.BottleneckOperation, s.Operations);
    }

    public async Task<RoutingSelectionDto> SelectAsync(RoutingSelectionRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, ct);
        var routings = await data.RoutingsWithOperations(false).Where(x => x.ProductId == r.ProductId).ToListAsync(ct);
        var criteria = new RoutingSelectionCriteria(r.ProductId, r.At ?? clock.UtcNow, r.PlantId, r.ProductionLineId, r.WorkCenterId, r.ProductVariantId, r.Quantity, r.Type);
        var ranked = RoutingSelector.Rank(routings, criteria).ToList();
        var candidates = ranked.Select(x => new RoutingCandidateDto(x.Routing.Id, x.Routing.Code, x.Routing.Type, x.Routing.Alternative, x.Revision.RevisionCode, x.Score)).ToList();
        if (ranked.Count == 0)
            return new RoutingSelectionDto(null, null, null, null, routings.Count == 0
                ? "The product has no routings."
                : "No active routing with a revision effective at that date matches the plant, line, work center, variant and quantity.", candidates);
        var best = ranked[0];
        var why = $"Routing {best.Routing.Code} rev {best.Revision.RevisionCode} was chosen: " + (best.Score == 0 ? "it is valid for every plant" : "it has the most specific matching scope")
                  + (ranked.Count > 1 ? $", ahead of {ranked.Count - 1} other candidate(s)." : ".");
        return new RoutingSelectionDto(best.Routing.Id, best.Routing.Code, best.Revision.Id, best.Revision.RevisionCode, why, candidates);
    }

    // ---- helpers ----------------------------------------------------------------------------------

    private static RoutingScope ScopeOf(RoutingRequest r) => new(r.PlantId, r.ProductionLineId, r.WorkCenterId, r.ProductVariantId, r.MinLotSize, r.MaxLotSize);

    private async Task ValidateScopeAsync(RoutingRequest r, CancellationToken ct)
    {
        var product = await Db.Products.AsNoTracking().Include(p => p.Variants).FirstOrDefaultAsync(p => p.Id == r.ProductId, ct)
                      ?? throw new ValidationFailedException(nameof(r.ProductId), "Product not found.");
        if (r.ProductVariantId is { } v && product.Variants.All(x => x.Id != v)) throw new ValidationFailedException(nameof(r.ProductVariantId), "The variant does not belong to the product.");
        if (r.PlantId is { } plant && !await Db.Plants.AnyAsync(p => p.Id == plant, ct)) throw new ValidationFailedException(nameof(r.PlantId), "Plant not found.");
        if (r.ProductionLineId is { } line)
        {
            var plantOfLine = await (from l in Db.ProductionLines
                                     join a in Db.ProductionAreas on l.ProductionAreaId equals a.Id
                                     join f in Db.Factories on a.FactoryId equals f.Id
                                     where l.Id == line
                                     select (Guid?)f.PlantId).FirstOrDefaultAsync(ct);
            if (plantOfLine is null) throw new ValidationFailedException(nameof(r.ProductionLineId), "Production line not found.");
            if (plantOfLine != r.PlantId) throw new ValidationFailedException(nameof(r.ProductionLineId), "The production line is not in the selected plant.");
        }
        if (r.WorkCenterId is { } wc && !await Db.WorkCenters.AnyAsync(w => w.Id == wc && w.ProductionLineId == r.ProductionLineId, ct))
            throw new ValidationFailedException(nameof(r.WorkCenterId), "The work center is not on the selected production line.");
    }

    private async Task<RoutingOperationData> OperationDataAsync(RoutingOperationRequest r, CancellationToken ct)
    {
        OperationDefinition? master = null;
        if (r.OperationDefinitionId is { } od)
            master = await Db.Operations.AsNoTracking().FirstOrDefaultAsync(o => o.Id == od, ct) ?? throw new ValidationFailedException(nameof(r.OperationDefinitionId), "Operation master not found.");
        var workCenterId = r.WorkCenterId ?? master?.DefaultWorkCenterId;
        if (workCenterId is { } wc && !await Db.WorkCenters.AnyAsync(w => w.Id == wc, ct)) throw new ValidationFailedException(nameof(r.WorkCenterId), "Work center not found.");
        if (r.MachineId is { } m)
        {
            var machineWc = await Db.Machines.Where(x => x.Id == m).Select(x => (Guid?)x.WorkCenterId).FirstOrDefaultAsync(ct)
                            ?? throw new ValidationFailedException(nameof(r.MachineId), "Machine not found.");
            if (workCenterId is not null && machineWc != workCenterId) throw new ValidationFailedException(nameof(r.MachineId), "The machine does not belong to the selected work center.");
            workCenterId ??= machineWc;
        }
        if (r.ResourceId is { } res && !await Db.Resources.AnyAsync(x => x.Id == res && x.IsActive, ct)) throw new ValidationFailedException(nameof(r.ResourceId), "Select an active resource.");
        var name = r.Name ?? master?.Name ?? throw new ValidationFailedException(nameof(r.Name), "Operation name is required.");
        return new RoutingOperationData(r.OperationNumber, name, r.Type ?? master?.Type ?? OperationType.Assembly, r.OperationDefinitionId, r.Description ?? master?.Description,
            workCenterId, r.MachineId, r.ResourceId, r.SetupTimeSeconds ?? master?.SetupTimeSeconds ?? 0, r.CycleTimeSeconds ?? master?.CycleTimeSeconds ?? 60,
            r.TeardownTimeSeconds, r.BaseQuantity, r.TaktTimeSeconds, r.LaborCount, r.SkillCode, r.IsReportingPoint, r.WorkInstructions);
    }

    private async Task<RoutingDto> MutateAsync(Guid routingId, string permission, Func<Routing, string?> action, CancellationToken ct)
    {
        await guard.DemandAsync(permission, ct);
        var routing = await data.LoadRoutingAsync(routingId, ct);
        var businessEvent = action(routing);
        if (businessEvent is not null) audit.Record(AuditAction.BusinessEvent, nameof(Routing), routing.Id.ToString(), $"Routing {routing.Code}: {businessEvent}");
        await Db.SaveChangesAsync(ct);
        return await MapAsync(routing, ct);
    }

    private async Task<RoutingRevisionDetailDto> MutateRevisionAsync(Guid routingId, Guid revisionId, Action<RoutingRevision> action, CancellationToken ct)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, ct);
        var routing = await data.LoadRoutingAsync(routingId, ct);
        var rev = routing.GetRevision(revisionId);
        action(rev);
        await Db.SaveChangesAsync(ct);
        return await MapRevisionAsync(routing, rev, ct);
    }

    private async Task<RoutingDto> MapAsync(Routing r, CancellationToken ct)
    {
        var product = await Db.Products.AsNoTracking().Where(p => p.Id == r.ProductId).Select(p => new { p.Code, p.Name }).FirstAsync(ct);
        var ecos = await data.ChangeOrderNumbersAsync(r.Revisions.Select(x => x.ChangeOrderId), ct);
        return new RoutingDto(r.Id, r.Code, r.Name, r.Description, r.ProductId, product.Code, product.Name, r.Type, r.Alternative, r.PlantId, r.ProductionLineId, r.WorkCenterId,
            r.ProductVariantId, r.MinLotSize, r.MaxLotSize, r.IsActive,
            r.Revisions.OrderBy(x => x.CreatedAtUtc).ThenBy(x => x.RevisionCode).Select(x => BomService.MapRevision(x, ecos)).ToList(), r.Version);
    }

    private async Task<RoutingRevisionDetailDto> MapRevisionAsync(Routing routing, RoutingRevision rev, CancellationToken ct)
    {
        var ops = rev.Operations.ToList();
        var wcIds = ops.Where(o => o.WorkCenterId != null).Select(o => o.WorkCenterId!.Value).Distinct().ToList();
        var machineIds = ops.Where(o => o.MachineId != null).Select(o => o.MachineId!.Value).Distinct().ToList();
        var resIds = ops.Where(o => o.ResourceId != null).Select(o => o.ResourceId!.Value).Distinct().ToList();
        var defIds = ops.Where(o => o.OperationDefinitionId != null).Select(o => o.OperationDefinitionId!.Value).Distinct().ToList();
        var toolIds = ops.SelectMany(o => o.Tools).Where(t => t.ToolId != null).Select(t => t.ToolId!.Value).Distinct().ToList();
        var wcs = await Db.WorkCenters.AsNoTracking().Where(x => wcIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Code, ct);
        var machines = await Db.Machines.AsNoTracking().Where(x => machineIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Code, ct);
        var resources = await Db.Resources.AsNoTracking().Where(x => resIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Code, ct);
        var defs = await Db.Operations.AsNoTracking().Where(x => defIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Code, ct);
        var tools = await Db.Tools.AsNoTracking().Where(x => toolIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Code, ct);
        var uoms = await data.UomCodesAsync(ct);
        var preds = RoutingNetwork.Predecessors(rev);

        // BOM-to-routing integration: components mapped to operations on the BOM in effect for this routing's scope.
        var boms = await data.BomsWithItems(false).Where(b => b.ProductId == routing.ProductId).ToListAsync(ct);
        var bomPick = BomSelector.Select(boms, BomUsage.Manufacturing, routing.PlantId, routing.ProductVariantId, clock.UtcNow);
        var bomItems = bomPick?.Revision.Items.ToList() ?? [];
        var materials = await data.MaterialsAsync(bomItems.Select(i => i.MaterialId), ct);
        OperationMaterialDto ToMaterial(BomItem i)
        {
            var m = materials.GetValueOrDefault(i.MaterialId);
            return new OperationMaterialDto(i.ItemNumber, i.MaterialId, m?.Code ?? "?", m?.Name ?? "Unknown material", i.Quantity, uoms.GetValueOrDefault(i.UomId, "?"), i.IsCritical, i.IsBackflushed);
        }
        var opNumbers = ops.Select(o => o.OperationNumber).ToHashSet();
        var unmapped = bomItems.Where(i => i.Category != BomItemCategory.Phantom && (i.OperationNumber is null || !opNumbers.Contains(i.OperationNumber.Value)))
            .OrderBy(i => i.ItemNumber).Select(ToMaterial).ToList();

        var ecos = await data.ChangeOrderNumbersAsync([rev.ChangeOrderId], ct);
        var dtoOps = ops.OrderBy(o => o.OperationNumber).Select(o => new RoutingOperationDto(o.Id, o.OperationNumber, o.Name, o.Description, o.Type, o.OperationDefinitionId,
            o.OperationDefinitionId is { } d ? defs.GetValueOrDefault(d) : null, o.WorkCenterId, o.WorkCenterId is { } w ? wcs.GetValueOrDefault(w) : null,
            o.MachineId, o.MachineId is { } m ? machines.GetValueOrDefault(m) : null, o.ResourceId, o.ResourceId is { } rs ? resources.GetValueOrDefault(rs) : null,
            o.SetupTimeSeconds, o.CycleTimeSeconds, o.TeardownTimeSeconds, o.BaseQuantity, o.TaktTimeSeconds, o.LaborCount, o.SkillCode, o.IsReportingPoint, o.WorkInstructions,
            preds.TryGetValue(o.OperationNumber, out var p) ? p.Order().ToList() : [],
            o.Tools.Select(t => new OperationToolDto(t.Id, t.ToolId, t.ToolId is { } tid ? tools.GetValueOrDefault(tid) : null, t.ToolType, t.Quantity, t.Notes)).ToList(),
            o.Checkpoints.OrderBy(c => c.Sequence).Select(c => new CheckpointDto(c.Id, c.Sequence, c.Characteristic, c.Type, c.NominalValue, c.LowerLimit, c.UpperLimit,
                c.UomId, c.UomId is { } u ? uoms.GetValueOrDefault(u) : null, c.SamplingRule, c.IsMandatory, c.BlocksCompletion, c.Instructions)).ToList(),
            bomItems.Where(i => i.OperationNumber == o.OperationNumber).OrderBy(i => i.ItemNumber).Select(ToMaterial).ToList())).ToList();

        var issues = RoutingNetwork.Validate(rev).Select(i => new IssueDto(i.Severity, i.ItemNumber, i.Message)).ToList();
        var bomLabel = bomPick is { } bp ? $"{bp.Bom.Usage} BOM {bp.Bom.Name} rev {bp.Revision.RevisionCode}" : null;
        return new RoutingRevisionDetailDto(routing.Id, BomService.MapRevision(rev, ecos), dtoOps,
            rev.Links.OrderBy(l => l.PredecessorNumber).ThenBy(l => l.SuccessorNumber).Select(l => new OperationLinkDto(l.Id, l.PredecessorNumber, l.SuccessorNumber)).ToList(),
            issues, bomLabel, unmapped);
    }
}
