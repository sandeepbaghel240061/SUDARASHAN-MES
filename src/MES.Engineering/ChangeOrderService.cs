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

public interface IChangeOrderService
{
    Task<PagedResult<ChangeOrderSummaryDto>> ListAsync(PageRequest page, ChangeOrderStatus? status = null, CancellationToken ct = default);
    Task<PagedResult<ChangeOrderSummaryDto>> ListNoticesAsync(PageRequest page, CancellationToken ct = default);
    Task<ChangeOrderDto> GetAsync(Guid id, CancellationToken ct = default);
    Task<ChangeOrderDto> CreateAsync(ChangeOrderRequest request, CancellationToken ct = default);
    Task<ChangeOrderDto> UpdateAsync(Guid id, ChangeOrderRequest request, CancellationToken ct = default);
    Task<ChangeOrderDto> AddItemAsync(Guid id, ChangeOrderItemRequest request, CancellationToken ct = default);
    Task<ChangeOrderDto> RemoveItemAsync(Guid id, Guid itemId, CancellationToken ct = default);
    Task<ChangeOrderDto> AddApprovalStepAsync(Guid id, ApprovalStepRequest request, CancellationToken ct = default);
    Task<ChangeOrderDto> RemoveApprovalStepAsync(Guid id, Guid stepId, CancellationToken ct = default);
    Task<ChangeOrderDto> SubmitAsync(Guid id, CancellationToken ct = default);
    Task<ChangeOrderDto> ApproveAsync(Guid id, DecisionRequest request, CancellationToken ct = default);
    Task<ChangeOrderDto> RejectAsync(Guid id, DecisionRequest request, CancellationToken ct = default);
    Task<ChangeOrderDto> ReturnForReworkAsync(Guid id, DecisionRequest request, CancellationToken ct = default);
    Task<ChangeOrderDto> ImplementAsync(Guid id, ImplementRequest request, CancellationToken ct = default);
    Task<ChangeOrderDto> CancelAsync(Guid id, DecisionRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<AffectedRevisionDto>> AvailableRevisionsAsync(string? search, CancellationToken ct = default);
}

/// <summary>
/// Engineering change orders and notices. The change order collects Draft BOM/routing revisions, runs a sequential
/// multi-step approval (approvers need engineering.approve; requester, submitter and earlier approvers are excluded),
/// and on implementation releases all revisions together and issues the change notice.
/// </summary>
internal sealed class ChangeOrderService(EngineeringData data, IBomService boms, IAccessGuard guard, IAuditTrail audit, IClock clock) : IChangeOrderService
{
    private IApplicationDbContext Db => data.Db;

    public static readonly string[] DefaultApprovalSteps = ["Engineering review", "Quality review"];

    public async Task<PagedResult<ChangeOrderSummaryDto>> ListAsync(PageRequest page, ChangeOrderStatus? status = null, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, ct);
        var q = Db.ChangeOrders.AsNoTracking();
        if (status is { } s) q = q.Where(c => c.Status == s);
        return await PageAsync(q, page, ct);
    }

    public async Task<PagedResult<ChangeOrderSummaryDto>> ListNoticesAsync(PageRequest page, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, ct);
        return await PageAsync(Db.ChangeOrders.AsNoTracking().Where(c => c.Status == ChangeOrderStatus.Implemented), page, ct);
    }

    private static async Task<PagedResult<ChangeOrderSummaryDto>> PageAsync(IQueryable<ChangeOrder> q, PageRequest page, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            q = q.Where(c => EF.Functions.Like(c.Number, pattern, "\\") || EF.Functions.Like(c.Title.ToUpper(), pattern, "\\")
                             || (c.NoticeNumber != null && EF.Functions.Like(c.NoticeNumber, pattern, "\\")));
        }
        var total = await q.CountAsync(ct);
        var rows = await q.Include(c => c.Items).Include(c => c.Approvals).AsSplitQuery()
            .OrderByDescending(c => c.CreatedAtUtc).Skip(page.Skip).Take(page.SafePageSize).ToListAsync(ct);
        return new PagedResult<ChangeOrderSummaryDto>(rows.Select(c => new ChangeOrderSummaryDto(c.Id, c.Number, c.Title, c.Reason, c.Priority, c.Status, c.RequestedBy,
            c.CreatedAtUtc, c.PlannedEffectiveDate, c.Items.Count, c.Status == ChangeOrderStatus.InReview ? c.CurrentStep?.StepName : null, c.NoticeNumber)).ToList(),
            total, page.SafePage, page.SafePageSize);
    }

    public async Task<ChangeOrderDto> GetAsync(Guid id, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, ct);
        return await MapAsync(await LoadAsync(id, ct, tracking: false), ct);
    }

    public async Task<ChangeOrderDto> CreateAsync(ChangeOrderRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, ct);
        var number = await NextNumberAsync("ECO", c => c.Number, ct);
        var co = new ChangeOrder(number, r.Title, r.Description, r.Reason, r.Priority, guard.ActorName);
        co.Update(r.Title, r.Description, r.Reason, r.Priority, r.PlannedEffectiveDate, r.ImpactAssessment, r.Disposition);
        foreach (var step in DefaultApprovalSteps) co.AddApprovalStep(step);
        Db.ChangeOrders.Add(co);
        await Db.SaveChangesAsync(ct);
        return await MapAsync(co, ct);
    }

    public async Task<ChangeOrderDto> UpdateAsync(Guid id, ChangeOrderRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, ct);
        var co = await LoadAsync(id, ct);
        if (r.Version is { } v) Db.ExpectVersion(co, v);
        co.Update(r.Title, r.Description, r.Reason, r.Priority, r.PlannedEffectiveDate, r.ImpactAssessment, r.Disposition);
        await Db.SaveChangesAsync(ct);
        return await MapAsync(co, ct);
    }

    public async Task<ChangeOrderDto> AddItemAsync(Guid id, ChangeOrderItemRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, ct);
        var co = await LoadAsync(id, ct);
        if (r.ObjectType == ChangeObjectType.BomRevision)
        {
            var bom = await data.LoadBomAsync(r.ObjectId, ct);
            ChangeOrderCoordinator.AddBomRevision(co, bom, bom.GetRevision(r.RevisionId), r.Description);
        }
        else
        {
            var routing = await data.LoadRoutingAsync(r.ObjectId, ct);
            ChangeOrderCoordinator.AddRoutingRevision(co, routing, routing.GetRevision(r.RevisionId), r.Description);
        }
        await Db.SaveChangesAsync(ct);
        return await MapAsync(co, ct);
    }

    public async Task<ChangeOrderDto> RemoveItemAsync(Guid id, Guid itemId, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, ct);
        var co = await LoadAsync(id, ct);
        var item = co.Items.FirstOrDefault(i => i.Id == itemId) ?? throw new NotFoundException("Change order item", itemId);
        var (bomRevs, routingRevs) = await LoadRevisionsAsync(co, ct);
        var revision = bomRevs.Select(x => (ControlledRevision)x.Revision).Concat(routingRevs.Select(x => x.Revision)).FirstOrDefault(x => x.Id == item.RevisionId);
        ChangeOrderCoordinator.RemoveItem(co, itemId, revision);
        await Db.SaveChangesAsync(ct);
        return await MapAsync(co, ct);
    }

    public Task<ChangeOrderDto> AddApprovalStepAsync(Guid id, ApprovalStepRequest r, CancellationToken ct = default)
        => MutateAsync(id, Permissions.Engineering.Manage, (co, _) => { co.AddApprovalStep(r.StepName); return Task.FromResult<string?>(null); }, ct);

    public Task<ChangeOrderDto> RemoveApprovalStepAsync(Guid id, Guid stepId, CancellationToken ct = default)
        => MutateAsync(id, Permissions.Engineering.Manage, (co, _) => { co.RemoveApprovalStep(stepId); return Task.FromResult<string?>(null); }, ct);

    public Task<ChangeOrderDto> SubmitAsync(Guid id, CancellationToken ct = default)
        => MutateAsync(id, Permissions.Engineering.Manage, async (co, revs) =>
        {
            // Every BOM revision must pass validation, every routing revision must have a valid network.
            foreach (var (bom, rev) in revs.Boms)
            {
                var v = await boms.ValidateAsync(bom.Id, rev.Id, ct);
                if (!v.CanSubmit)
                    throw new ConflictException($"BOM {bom.Name} rev {rev.RevisionCode} has validation errors: " + string.Join(" ", v.Issues.Where(i => i.Severity == IssueSeverity.Error).Select(i => i.Message)));
            }
            foreach (var (routing, rev) in revs.Routings)
            {
                var errors = RoutingNetwork.Validate(rev).Where(i => i.Severity == IssueSeverity.Error).ToList();
                if (errors.Count > 0) throw new ConflictException($"Routing {routing.Code} rev {rev.RevisionCode}: {errors[0].Message}");
            }
            ChangeOrderCoordinator.Submit(co, revs.All, guard.ActorName, clock.UtcNow);
            return "submitted for approval";
        }, ct);

    public Task<ChangeOrderDto> ApproveAsync(Guid id, DecisionRequest r, CancellationToken ct = default)
        => MutateAsync(id, Permissions.Engineering.Approve, (co, _) =>
        {
            var step = co.CurrentStep?.StepName;
            var complete = co.Approve(guard.ActorName, clock.UtcNow, r.Comment);
            return Task.FromResult<string?>(complete ? $"step '{step}' approved; change order approved" : $"step '{step}' approved");
        }, ct);

    public Task<ChangeOrderDto> RejectAsync(Guid id, DecisionRequest r, CancellationToken ct = default)
        => MutateAsync(id, Permissions.Engineering.Approve, (co, revs) =>
        {
            ChangeOrderCoordinator.Reject(co, revs.All, guard.ActorName, clock.UtcNow, r.Comment ?? "");
            return Task.FromResult<string?>("rejected; its revisions were returned to Draft and released from the change order");
        }, ct);

    public Task<ChangeOrderDto> ReturnForReworkAsync(Guid id, DecisionRequest r, CancellationToken ct = default)
        => MutateAsync(id, Permissions.Engineering.Approve, (co, revs) =>
        {
            ChangeOrderCoordinator.ReturnForRework(co, revs.All, guard.ActorName, clock.UtcNow, r.Comment ?? "");
            return Task.FromResult<string?>("returned to Draft for rework");
        }, ct);

    public async Task<ChangeOrderDto> ImplementAsync(Guid id, ImplementRequest r, CancellationToken ct = default)
    {
        var notice = await NextNumberAsync("ECN", c => c.NoticeNumber!, ct);
        return await MutateAsync(id, Permissions.Engineering.Approve, (co, revs) =>
        {
            ChangeOrderCoordinator.Implement(co, revs.Boms, revs.Routings, guard.ActorName, clock.UtcNow, notice, r.NoticeText);
            foreach (var (bom, rev) in revs.Boms)
                audit.Record(AuditAction.BusinessEvent, nameof(Bom), bom.Id.ToString(), $"{bom.Describe()}: revision {rev.RevisionCode} released by change order {co.Number}");
            foreach (var (routing, rev) in revs.Routings)
                audit.Record(AuditAction.BusinessEvent, nameof(Routing), routing.Id.ToString(), $"Routing {routing.Code}: revision {rev.RevisionCode} released by change order {co.Number}");
            return Task.FromResult<string?>($"implemented; change notice {notice} issued, effective {co.EffectiveFrom:yyyy-MM-dd}");
        }, ct);
    }

    public Task<ChangeOrderDto> CancelAsync(Guid id, DecisionRequest r, CancellationToken ct = default)
        => MutateAsync(id, Permissions.Engineering.Manage, (co, revs) =>
        {
            ChangeOrderCoordinator.Cancel(co, revs.All, guard.ActorName, clock.UtcNow, r.Comment ?? "");
            return Task.FromResult<string?>("cancelled");
        }, ct);

    public async Task<IReadOnlyList<AffectedRevisionDto>> AvailableRevisionsAsync(string? search, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, ct);
        var pattern = string.IsNullOrWhiteSpace(search) ? null : QueryExtensions.LikePattern(search);
        var bomRows = await (from b in Db.Boms.AsNoTracking()
                             from r in b.Revisions
                             join p in Db.Products on b.ProductId equals p.Id
                             where r.Status == RevisionStatus.Draft && r.ChangeOrderId == null
                             where pattern == null || EF.Functions.Like(p.Code, pattern, "\\") || EF.Functions.Like(b.Name.ToUpper(), pattern, "\\")
                             select new AffectedRevisionDto(ChangeObjectType.BomRevision, b.Id, r.Id, p.Code + " · " + b.Name + " rev " + r.RevisionCode, r.Status))
            .Take(100).ToListAsync(ct);
        var routingRows = await (from x in Db.Routings.AsNoTracking()
                                 from r in x.Revisions
                                 join p in Db.Products on x.ProductId equals p.Id
                                 where r.Status == RevisionStatus.Draft && r.ChangeOrderId == null
                                 where pattern == null || EF.Functions.Like(p.Code, pattern, "\\") || EF.Functions.Like(x.Code, pattern, "\\")
                                 select new AffectedRevisionDto(ChangeObjectType.RoutingRevision, x.Id, r.Id, p.Code + " · Routing " + x.Code + " rev " + r.RevisionCode, r.Status))
            .Take(100).ToListAsync(ct);
        return [.. bomRows.OrderBy(x => x.Label), .. routingRows.OrderBy(x => x.Label)];
    }

    // ---- helpers ----------------------------------------------------------------------------------

    private sealed record Revisions(List<(Bom Bom, BomRevision Revision)> Boms, List<(Routing Routing, RoutingRevision Revision)> Routings)
    {
        public IReadOnlyCollection<ControlledRevision> All => [.. Boms.Select(b => (ControlledRevision)b.Revision), .. Routings.Select(r => (ControlledRevision)r.Revision)];
    }

    private async Task<ChangeOrderDto> MutateAsync(Guid id, string permission, Func<ChangeOrder, Revisions, Task<string?>> action, CancellationToken ct)
    {
        await guard.DemandAsync(permission, ct);
        var co = await LoadAsync(id, ct);
        var (b, r) = await LoadRevisionsAsync(co, ct);
        var businessEvent = await action(co, new Revisions(b, r));
        if (businessEvent is not null) audit.Record(AuditAction.BusinessEvent, nameof(ChangeOrder), co.Id.ToString(), $"Change order {co.Number} {businessEvent}");
        await Db.SaveChangesAsync(ct);
        return await MapAsync(co, ct);
    }

    private async Task<ChangeOrder> LoadAsync(Guid id, CancellationToken ct, bool tracking = true)
        => await (tracking ? Db.ChangeOrders : Db.ChangeOrders.AsNoTracking()).Include(c => c.Items).Include(c => c.Approvals).AsSplitQuery()
               .FirstOrDefaultAsync(c => c.Id == id, ct) ?? throw new NotFoundException("Change order", id);

    private async Task<(List<(Bom Bom, BomRevision Revision)> Boms, List<(Routing Routing, RoutingRevision Revision)> Routings)> LoadRevisionsAsync(ChangeOrder co, CancellationToken ct)
    {
        var bomIds = co.Items.Where(i => i.ObjectType == ChangeObjectType.BomRevision).Select(i => i.ObjectId).Distinct().ToList();
        var routingIds = co.Items.Where(i => i.ObjectType == ChangeObjectType.RoutingRevision).Select(i => i.ObjectId).Distinct().ToList();
        var bomList = bomIds.Count == 0 ? [] : await data.BomsWithItems(true).Where(b => bomIds.Contains(b.Id)).ToListAsync(ct);
        var routingList = routingIds.Count == 0 ? [] : await data.RoutingsWithOperations(true).Where(r => routingIds.Contains(r.Id)).ToListAsync(ct);
        var b = new List<(Bom Bom, BomRevision Revision)>();
        var r = new List<(Routing Routing, RoutingRevision Revision)>();
        foreach (var item in co.Items)
        {
            if (item.ObjectType == ChangeObjectType.BomRevision)
            {
                var bom = bomList.FirstOrDefault(x => x.Id == item.ObjectId) ?? throw new NotFoundException("BOM", item.ObjectId);
                b.Add((bom, bom.GetRevision(item.RevisionId)));
            }
            else
            {
                var routing = routingList.FirstOrDefault(x => x.Id == item.ObjectId) ?? throw new NotFoundException("Routing", item.ObjectId);
                r.Add((routing, routing.GetRevision(item.RevisionId)));
            }
        }
        return (b, r);
    }

    /// <summary>Next yearly sequence number, e.g. ECO-2026-0001. A rare concurrent clash surfaces as a conflict on save.</summary>
    private async Task<string> NextNumberAsync(string prefix, System.Linq.Expressions.Expression<Func<ChangeOrder, string>> field, CancellationToken ct)
    {
        var stem = $"{prefix}-{clock.UtcNow:yyyy}-";
        var numbers = await Db.ChangeOrders.IgnoreQueryFilters().Select(field).Where(n => n != null && n.StartsWith(stem)).ToListAsync(ct);
        var max = numbers.Select(n => int.TryParse(n[stem.Length..], out var v) ? v : 0).DefaultIfEmpty(0).Max();
        return $"{stem}{max + 1:0000}";
    }

    private async Task<ChangeOrderDto> MapAsync(ChangeOrder c, CancellationToken ct)
    {
        var revisionIds = c.Items.Select(i => i.RevisionId).ToList();
        var bomStatuses = await Db.Boms.AsNoTracking().SelectMany(b => b.Revisions).Where(r => revisionIds.Contains(r.Id)).ToDictionaryAsync(r => r.Id, r => r.Status, ct);
        var routingStatuses = await Db.Routings.AsNoTracking().SelectMany(b => b.Revisions).Where(r => revisionIds.Contains(r.Id)).ToDictionaryAsync(r => r.Id, r => r.Status, ct);
        RevisionStatus? StatusOf(Guid id) => bomStatuses.TryGetValue(id, out var s) ? s : routingStatuses.TryGetValue(id, out var t) ? t : null;
        return new ChangeOrderDto(c.Id, c.Number, c.Title, c.Description, c.Reason, c.Priority, c.Status, c.RequestedBy, c.PlannedEffectiveDate, c.ImpactAssessment,
            c.Disposition, c.SubmittedBy, c.SubmittedAtUtc, c.ClosedBy, c.ClosedAtUtc, c.ClosingComment, c.ImplementedBy, c.ImplementedAtUtc, c.EffectiveFrom,
            c.NoticeNumber, c.NoticeText,
            c.Items.OrderBy(i => i.Label).Select(i => new ChangeOrderItemDto(i.Id, i.ObjectType, i.ObjectId, i.RevisionId, i.Label, i.Description, StatusOf(i.RevisionId))).ToList(),
            c.Approvals.OrderBy(a => a.Sequence).Select(a => new ChangeOrderApprovalDto(a.Id, a.Sequence, a.StepName, a.Decision, a.DecidedBy, a.DecidedAtUtc, a.Comment)).ToList(),
            c.CreatedAtUtc, c.Version);
    }
}
