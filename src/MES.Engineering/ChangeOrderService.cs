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
    Task<PagedResult<ChangeOrderSummaryDto>> ListAsync(
        PageRequest page,
        ChangeOrderStatus? status = null,
        CancellationToken cancellationToken = default);

    Task<PagedResult<ChangeOrderSummaryDto>> ListNoticesAsync(
        PageRequest page,
        CancellationToken cancellationToken = default);

    Task<ChangeOrderDto> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ChangeOrderDto> CreateAsync(ChangeOrderRequest request, CancellationToken cancellationToken = default);

    Task<ChangeOrderDto> UpdateAsync(
        Guid id,
        ChangeOrderRequest request,
        CancellationToken cancellationToken = default);

    Task<ChangeOrderDto> AddItemAsync(
        Guid id,
        ChangeOrderItemRequest request,
        CancellationToken cancellationToken = default);

    Task<ChangeOrderDto> RemoveItemAsync(Guid id, Guid itemId, CancellationToken cancellationToken = default);

    Task<ChangeOrderDto> AddApprovalStepAsync(
        Guid id,
        ApprovalStepRequest request,
        CancellationToken cancellationToken = default);

    Task<ChangeOrderDto> RemoveApprovalStepAsync(Guid id, Guid stepId, CancellationToken cancellationToken = default);
    Task<ChangeOrderDto> SubmitAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ChangeOrderDto> ApproveAsync(Guid id, DecisionRequest request, CancellationToken cancellationToken = default);
    Task<ChangeOrderDto> RejectAsync(Guid id, DecisionRequest request, CancellationToken cancellationToken = default);

    Task<ChangeOrderDto> ReturnForReworkAsync(
        Guid id,
        DecisionRequest request,
        CancellationToken cancellationToken = default);

    Task<ChangeOrderDto> ImplementAsync(
        Guid id,
        ImplementRequest request,
        CancellationToken cancellationToken = default);

    Task<ChangeOrderDto> CancelAsync(Guid id, DecisionRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AffectedRevisionDto>> AvailableRevisionsAsync(
        string? search,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Engineering change orders and notices. The change order collects Draft BOM/routing revisions, runs a sequential
/// multi-step approval (approvers need engineering.approve; requester, submitter and earlier approvers are excluded),
/// and on implementation releases all revisions together and issues the change notice.
/// </summary>
internal sealed class ChangeOrderService(
    EngineeringData data,
    IBomService boms,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock) : IChangeOrderService
{
    private IApplicationDbContext Db => data.Db;

    public static readonly string[] DefaultApprovalSteps = ["Engineering review", "Quality review"];

    public async Task<PagedResult<ChangeOrderSummaryDto>> ListAsync(
        PageRequest page,
        ChangeOrderStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, cancellationToken);
        var changeOrderQuery = Db.ChangeOrders.AsNoTracking();
        if (status is { } changeOrderStatus)
        {
            changeOrderQuery = changeOrderQuery.Where(changeOrder => changeOrder.Status == changeOrderStatus);
        }
        return await PageAsync(changeOrderQuery, page, cancellationToken);
    }

    public async Task<PagedResult<ChangeOrderSummaryDto>> ListNoticesAsync(
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, cancellationToken);
        return await PageAsync(
            Db.ChangeOrders.AsNoTracking().Where(changeOrder => changeOrder.Status == ChangeOrderStatus.Implemented),
            page,
            cancellationToken);
    }

    private static async Task<PagedResult<ChangeOrderSummaryDto>> PageAsync(
        IQueryable<ChangeOrder> changeOrderQuery,
        PageRequest page,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            changeOrderQuery = changeOrderQuery.Where(changeOrder => EF.Functions.Like(
                changeOrder.Number,
                pattern,
                "\\")
                || EF.Functions.Like(changeOrder.Title.ToUpper(), pattern, "\\")
                || (changeOrder.NoticeNumber != null && EF.Functions.Like(changeOrder.NoticeNumber, pattern, "\\")));
        }
        var total = await changeOrderQuery.CountAsync(cancellationToken);
        var rows = await changeOrderQuery
            .Include(changeOrder => changeOrder.Items)
            .Include(changeOrder => changeOrder.Approvals)
            .AsSplitQuery()
            .OrderByDescending(changeOrder => changeOrder.CreatedAtUtc)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .ToListAsync(cancellationToken);
        return new PagedResult<ChangeOrderSummaryDto>(
            rows
                .Select(changeOrder => new ChangeOrderSummaryDto(
                    changeOrder.Id,
                    changeOrder.Number,
                    changeOrder.Title,
                    changeOrder.Reason,
                    changeOrder.Priority,
                    changeOrder.Status,
                    changeOrder.RequestedBy,
                    changeOrder.CreatedAtUtc,
                    changeOrder.PlannedEffectiveDate,
                    changeOrder.Items.Count,
                    changeOrder.Status == ChangeOrderStatus.InReview ? changeOrder.CurrentStep?.StepName : null,
                    changeOrder.NoticeNumber))
                .ToList(),
            total,
            page.SafePage,
            page.SafePageSize);
    }

    public async Task<ChangeOrderDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, cancellationToken);
        return await MapAsync(await LoadAsync(id, cancellationToken, tracking: false), cancellationToken);
    }

    public async Task<ChangeOrderDto> CreateAsync(
        ChangeOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, cancellationToken);
        var number = await NextNumberAsync("ECO", changeOrder => changeOrder.Number, cancellationToken);
        var createdChangeOrder = new ChangeOrder(
            number,
            request.Title,
            request.Description,
            request.Reason,
            request.Priority,
            guard.ActorName);
        createdChangeOrder.Update(
            request.Title,
            request.Description,
            request.Reason,
            request.Priority,
            request.PlannedEffectiveDate,
            request.ImpactAssessment,
            request.Disposition);
        foreach (var step in DefaultApprovalSteps)
        {
            createdChangeOrder.AddApprovalStep(step);
        }
        Db.ChangeOrders.Add(createdChangeOrder);
        await Db.SaveChangesAsync(cancellationToken);
        return await MapAsync(createdChangeOrder, cancellationToken);
    }

    public async Task<ChangeOrderDto> UpdateAsync(
        Guid id,
        ChangeOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, cancellationToken);
        var changeOrder = await LoadAsync(id, cancellationToken);
        if (request.Version is { } version)
        {
            Db.ExpectVersion(changeOrder, version);
        }
        changeOrder.Update(
            request.Title,
            request.Description,
            request.Reason,
            request.Priority,
            request.PlannedEffectiveDate,
            request.ImpactAssessment,
            request.Disposition);
        await Db.SaveChangesAsync(cancellationToken);
        return await MapAsync(changeOrder, cancellationToken);
    }

    public async Task<ChangeOrderDto> AddItemAsync(
        Guid id,
        ChangeOrderItemRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, cancellationToken);
        var changeOrder = await LoadAsync(id, cancellationToken);
        if (request.ObjectType == ChangeObjectType.BomRevision)
        {
            var bom = await data.LoadBomAsync(request.ObjectId, cancellationToken);
            ChangeOrderCoordinator.AddBomRevision(
                changeOrder,
                bom,
                bom.GetRevision(request.RevisionId),
                request.Description);
        }
        else
        {
            var routing = await data.LoadRoutingAsync(request.ObjectId, cancellationToken);
            ChangeOrderCoordinator.AddRoutingRevision(
                changeOrder,
                routing,
                routing.GetRevision(request.RevisionId),
                request.Description);
        }
        await Db.SaveChangesAsync(cancellationToken);
        return await MapAsync(changeOrder, cancellationToken);
    }

    public async Task<ChangeOrderDto> RemoveItemAsync(
        Guid id,
        Guid itemId,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, cancellationToken);
        var changeOrder = await LoadAsync(id, cancellationToken);
        var item = changeOrder.Items.FirstOrDefault(changeOrderItem => changeOrderItem.Id == itemId)
            ?? throw new NotFoundException("Change order item", itemId);
        var (bomRevisions, routingRevisions) = await LoadRevisionsAsync(changeOrder, cancellationToken);
        var revision = bomRevisions
            .Select(bomRevision => (ControlledRevision)bomRevision.Revision)
            .Concat(routingRevisions.Select(routingRevision => routingRevision.Revision))
            .FirstOrDefault(controlledRevision => controlledRevision.Id == item.RevisionId);
        ChangeOrderCoordinator.RemoveItem(changeOrder, itemId, revision);
        await Db.SaveChangesAsync(cancellationToken);
        return await MapAsync(changeOrder, cancellationToken);
    }

    public Task<ChangeOrderDto> AddApprovalStepAsync(
        Guid id,
        ApprovalStepRequest request,
        CancellationToken cancellationToken = default)
    {
        return MutateAsync(id, Permissions.Engineering.Manage, (changeOrder, _) => {
            changeOrder.AddApprovalStep(request.StepName);
            return Task.FromResult<string?>(null);
        }, cancellationToken);
    }

    public Task<ChangeOrderDto> RemoveApprovalStepAsync(
        Guid id,
        Guid stepId,
        CancellationToken cancellationToken = default)
    {
        return MutateAsync(id, Permissions.Engineering.Manage, (changeOrder, _) => {
            changeOrder.RemoveApprovalStep(stepId);
            return Task.FromResult<string?>(null);
        }, cancellationToken);
    }

    public Task<ChangeOrderDto> SubmitAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return MutateAsync(id, Permissions.Engineering.Manage, async (changeOrder, revisions) =>
            {
                // Every BOM revision must pass validation, every routing revision must have a valid network.
                foreach (var (bom, revision) in revisions.Boms)
                {
                    var bomValidationDto = await boms.ValidateAsync(bom.Id, revision.Id, cancellationToken);
                    if (!bomValidationDto.CanSubmit)
                    {
                        throw new ConflictException(
                            $"BOM {bom.Name} rev {revision.RevisionCode} has validation errors: " + string.Join(
                            " ",
                            bomValidationDto.Issues
                                .Where(issueDto => issueDto.Severity == IssueSeverity.Error)
                                .Select(issueDto => issueDto.Message)));
                    }
                }
                foreach (var (routing, otherRevision) in revisions.Routings)
                {
                    var errors = RoutingNetwork
                        .Validate(otherRevision)
                        .Where(validationIssue => validationIssue.Severity == IssueSeverity.Error)
                        .ToList();
                    if (errors.Count > 0)
                    {
                        throw new ConflictException(
                            $"Routing {routing.Code} rev {otherRevision.RevisionCode}: {errors[0].Message}");
                    }
                }
                ChangeOrderCoordinator.Submit(changeOrder, revisions.All, guard.ActorName, clock.UtcNow);
                return "submitted for approval";
            }, cancellationToken);
    }

    public Task<ChangeOrderDto> ApproveAsync(
        Guid id,
        DecisionRequest request,
        CancellationToken cancellationToken = default)
    {
        return MutateAsync(id, Permissions.Engineering.Approve, (changeOrder, _) =>
            {
                var step = changeOrder.CurrentStep?.StepName;
                var complete = changeOrder.Approve(guard.ActorName, clock.UtcNow, request.Comment);
                return Task.FromResult<string?>(complete
                    ? $"step '{step}' approved; change order approved"
                    : $"step '{step}' approved");
            }, cancellationToken);
    }

    public Task<ChangeOrderDto> RejectAsync(
        Guid id,
        DecisionRequest request,
        CancellationToken cancellationToken = default)
    {
        return MutateAsync(id, Permissions.Engineering.Approve, (changeOrder, revisions) =>
            {
                ChangeOrderCoordinator.Reject(
                    changeOrder,
                    revisions.All,
                    guard.ActorName,
                    clock.UtcNow,
                    request.Comment ?? "");
                return Task.FromResult<string?>(
                    "rejected; its revisions were returned to Draft and released from the change order");
            }, cancellationToken);
    }

    public Task<ChangeOrderDto> ReturnForReworkAsync(
        Guid id,
        DecisionRequest request,
        CancellationToken cancellationToken = default)
    {
        return MutateAsync(id, Permissions.Engineering.Approve, (changeOrder, revisions) =>
            {
                ChangeOrderCoordinator.ReturnForRework(
                    changeOrder,
                    revisions.All,
                    guard.ActorName,
                    clock.UtcNow,
                    request.Comment ?? "");
                return Task.FromResult<string?>("returned to Draft for rework");
            }, cancellationToken);
    }

    public async Task<ChangeOrderDto> ImplementAsync(
        Guid id,
        ImplementRequest request,
        CancellationToken cancellationToken = default)
    {
        var notice = await NextNumberAsync("ECN", changeOrder => changeOrder.NoticeNumber!, cancellationToken);
        return await MutateAsync(id, Permissions.Engineering.Approve, (changeOrder, revisions) =>
        {
            ChangeOrderCoordinator.Implement(
                changeOrder,
                revisions.Boms,
                revisions.Routings,
                guard.ActorName,
                clock.UtcNow,
                notice,
                request.NoticeText);
            foreach (var (bom, revision) in revisions.Boms)
            {
                audit.Record(
                    AuditAction.BusinessEvent,
                    nameof(Bom),
                    bom.Id.ToString(),
                    $"{bom.Describe()}: revision {revision.RevisionCode} released by change order {changeOrder.Number}");
            }
            foreach (var (routing, otherRevision) in revisions.Routings)
            {
                audit.Record(
                    AuditAction.BusinessEvent,
                    nameof(Routing),
                    routing.Id.ToString(),
                    $"Routing {routing.Code}: revision {otherRevision.RevisionCode} released by change order {changeOrder.Number}");
            }
            return Task.FromResult<string?>(
                $"implemented; change notice {notice} issued, effective {changeOrder.EffectiveFrom:yyyy-MM-dd}");
        }, cancellationToken);
    }

    public Task<ChangeOrderDto> CancelAsync(
        Guid id,
        DecisionRequest request,
        CancellationToken cancellationToken = default)
    {
        return MutateAsync(id, Permissions.Engineering.Manage, (changeOrder, revisions) =>
            {
                ChangeOrderCoordinator.Cancel(
                    changeOrder,
                    revisions.All,
                    guard.ActorName,
                    clock.UtcNow,
                    request.Comment ?? "");
                return Task.FromResult<string?>("cancelled");
            }, cancellationToken);
    }

    public async Task<IReadOnlyList<AffectedRevisionDto>> AvailableRevisionsAsync(
        string? search,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, cancellationToken);
        var pattern = string.IsNullOrWhiteSpace(search) ? null : QueryExtensions.LikePattern(search);
        var bomRows = await (from bom in Db.Boms.AsNoTracking()
                             from bomRevision in bom.Revisions
                             join product in Db.Products on bom.ProductId equals product.Id
                             where bomRevision.Status == RevisionStatus.Draft && bomRevision.ChangeOrderId == null
                             where pattern == null
                                 || EF.Functions.Like(product.Code, pattern, "\\")
                                 || EF.Functions.Like(bom.Name.ToUpper(), pattern, "\\")
                             select new AffectedRevisionDto(
                                 ChangeObjectType.BomRevision,
                                 bom.Id,
                                 bomRevision.Id,
                                 product.Code + " · " + bom.Name + " rev " + bomRevision.RevisionCode,
                                 bomRevision.Status))
            .Take(100).ToListAsync(cancellationToken);
        var routingRows = await (from routing in Db.Routings.AsNoTracking()
                                 from routingRevision in routing.Revisions
                                 join product in Db.Products on routing.ProductId equals product.Id
                                 where routingRevision.Status == RevisionStatus.Draft
                                     && routingRevision.ChangeOrderId == null
                                 where pattern == null
                                     || EF.Functions.Like(product.Code, pattern, "\\")
                                     || EF.Functions.Like(routing.Code, pattern, "\\")
                                 select new AffectedRevisionDto(
                                     ChangeObjectType.RoutingRevision,
                                     routing.Id,
                                     routingRevision.Id,
                                     product.Code + " · Routing " + routing.Code + " rev " + routingRevision.RevisionCode,
                                     routingRevision.Status))
            .Take(100).ToListAsync(cancellationToken);
        return [
            .. bomRows.OrderBy(affectedRevisionDto => affectedRevisionDto.Label),
            .. routingRows.OrderBy(affectedRevisionDto => affectedRevisionDto.Label)];
    }

    // ---- helpers ----------------------------------------------------------------------------------

    private sealed record Revisions(
        List<(Bom Bom, BomRevision Revision)> Boms,
        List<(Routing Routing, RoutingRevision Revision)> Routings)
    {
        public IReadOnlyCollection<ControlledRevision> All => [
            .. Boms.Select(bom => (ControlledRevision)bom.Revision),
            .. Routings.Select(routing => (ControlledRevision)routing.Revision)];
    }

    private async Task<ChangeOrderDto> MutateAsync(
        Guid id,
        string permission,
        Func<ChangeOrder, Revisions, Task<string?>> action,
        CancellationToken cancellationToken)
    {
        await guard.DemandAsync(permission, cancellationToken);
        var changeOrder = await LoadAsync(id, cancellationToken);
        var (bomRevisions, routingRevisions) = await LoadRevisionsAsync(changeOrder, cancellationToken);
        var businessEvent = await action(changeOrder, new Revisions(bomRevisions, routingRevisions));
        if (businessEvent is not null)
        {
            audit.Record(
                AuditAction.BusinessEvent,
                nameof(ChangeOrder),
                changeOrder.Id.ToString(),
                $"Change order {changeOrder.Number} {businessEvent}");
        }
        await Db.SaveChangesAsync(cancellationToken);
        return await MapAsync(changeOrder, cancellationToken);
    }

    private async Task<ChangeOrder> LoadAsync(Guid id, CancellationToken cancellationToken, bool tracking = true)
    {
        return await (tracking
            ? Db.ChangeOrders
            : Db.ChangeOrders.AsNoTracking()).Include(changeOrder => changeOrder.Items)
            .Include(changeOrder => changeOrder.Approvals)
            .AsSplitQuery()
            .FirstOrDefaultAsync(changeOrder => changeOrder.Id == id, cancellationToken)
            ?? throw new NotFoundException("Change order", id);
    }

    private async Task<(List<(Bom Bom, BomRevision Revision)> Boms, List<(Routing Routing, RoutingRevision Revision)> Routings)> LoadRevisionsAsync(
        ChangeOrder changeOrder,
        CancellationToken cancellationToken)
    {
        var bomIds = changeOrder.Items
            .Where(changeOrderItem => changeOrderItem.ObjectType == ChangeObjectType.BomRevision)
            .Select(changeOrderItem => changeOrderItem.ObjectId)
            .Distinct()
            .ToList();
        var routingIds = changeOrder.Items
            .Where(changeOrderItem => changeOrderItem.ObjectType == ChangeObjectType.RoutingRevision)
            .Select(changeOrderItem => changeOrderItem.ObjectId)
            .Distinct()
            .ToList();
        var bomList = bomIds.Count == 0
            ? []
            : await data.BomsWithItems(true).Where(bom => bomIds.Contains(bom.Id)).ToListAsync(cancellationToken);
        var routingList = routingIds.Count == 0
            ? []
            : await data
                .RoutingsWithOperations(true)
                .Where(routing => routingIds.Contains(routing.Id))
                .ToListAsync(cancellationToken);
        var bomRevisions = new List<(Bom Bom, BomRevision Revision)>();
        var routingRevisions = new List<(Routing Routing, RoutingRevision Revision)>();
        foreach (var item in changeOrder.Items)
        {
            if (item.ObjectType == ChangeObjectType.BomRevision)
            {
                var bom = bomList.FirstOrDefault(existingBom => existingBom.Id == item.ObjectId)
                    ?? throw new NotFoundException("BOM", item.ObjectId);
                bomRevisions.Add((bom, bom.GetRevision(item.RevisionId)));
            }
            else
            {
                var routing = routingList.FirstOrDefault(existingRouting => existingRouting.Id == item.ObjectId)
                    ?? throw new NotFoundException("Routing", item.ObjectId);
                routingRevisions.Add((routing, routing.GetRevision(item.RevisionId)));
            }
        }
        return (bomRevisions, routingRevisions);
    }

    /// <summary>Next yearly sequence number, e.g. ECO-2026-0001. A rare concurrent clash surfaces as a conflict on save.</summary>
    private async Task<string> NextNumberAsync(
        string prefix,
        System.Linq.Expressions.Expression<Func<ChangeOrder, string>> field,
        CancellationToken cancellationToken)
    {
        var stem = $"{prefix}-{clock.UtcNow:yyyy}-";
        var numbers = await Db.ChangeOrders
            .IgnoreQueryFilters()
            .Select(field)
            .Where(changeOrder => changeOrder != null && changeOrder.StartsWith(stem))
            .ToListAsync(cancellationToken);
        var max = numbers
            .Select(number => int.TryParse(number[stem.Length..], out var parsedNumber) ? parsedNumber : 0)
            .DefaultIfEmpty(0)
            .Max();
        return $"{stem}{max + 1:0000}";
    }

    private async Task<ChangeOrderDto> MapAsync(ChangeOrder changeOrder, CancellationToken cancellationToken)
    {
        var revisionIds = changeOrder.Items.Select(changeOrderItem => changeOrderItem.RevisionId).ToList();
        var bomStatuses = await Db.Boms
            .AsNoTracking()
            .SelectMany(bom => bom.Revisions)
            .Where(bomRevision => revisionIds.Contains(bomRevision.Id))
            .ToDictionaryAsync(bomRevision => bomRevision.Id, bomRevision => bomRevision.Status, cancellationToken);
        var routingStatuses = await Db.Routings
            .AsNoTracking()
            .SelectMany(routing => routing.Revisions)
            .Where(routingRevision => revisionIds.Contains(routingRevision.Id))
            .ToDictionaryAsync(
                routingRevision => routingRevision.Id,
                routingRevision => routingRevision.Status,
                cancellationToken);
        RevisionStatus? StatusOf(Guid id)
        {
            return bomStatuses.TryGetValue(id, out var revisionStatus) ? revisionStatus
                : routingStatuses.TryGetValue(id, out var routingRevisionStatus) ? routingRevisionStatus
                : null;
        }
        return new ChangeOrderDto(
            changeOrder.Id,
            changeOrder.Number,
            changeOrder.Title,
            changeOrder.Description,
            changeOrder.Reason,
            changeOrder.Priority,
            changeOrder.Status,
            changeOrder.RequestedBy,
            changeOrder.PlannedEffectiveDate,
            changeOrder.ImpactAssessment,
            changeOrder.Disposition,
            changeOrder.SubmittedBy,
            changeOrder.SubmittedAtUtc,
            changeOrder.ClosedBy,
            changeOrder.ClosedAtUtc,
            changeOrder.ClosingComment,
            changeOrder.ImplementedBy,
            changeOrder.ImplementedAtUtc,
            changeOrder.EffectiveFrom,
            changeOrder.NoticeNumber,
            changeOrder.NoticeText,
            changeOrder.Items
                .OrderBy(changeOrderItem => changeOrderItem.Label)
                .Select(changeOrderItem => new ChangeOrderItemDto(
                    changeOrderItem.Id,
                    changeOrderItem.ObjectType,
                    changeOrderItem.ObjectId,
                    changeOrderItem.RevisionId,
                    changeOrderItem.Label,
                    changeOrderItem.Description,
                    StatusOf(changeOrderItem.RevisionId)))
                .ToList(),
            changeOrder.Approvals
                .OrderBy(changeOrderApproval => changeOrderApproval.Sequence)
                .Select(changeOrderApproval => new ChangeOrderApprovalDto(
                    changeOrderApproval.Id,
                    changeOrderApproval.Sequence,
                    changeOrderApproval.StepName,
                    changeOrderApproval.Decision,
                    changeOrderApproval.DecidedBy,
                    changeOrderApproval.DecidedAtUtc,
                    changeOrderApproval.Comment))
                .ToList(),
            changeOrder.CreatedAtUtc,
            changeOrder.Version);
    }
}
