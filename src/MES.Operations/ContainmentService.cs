using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Containment;
using MES.Domain.Inventory;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Operations;

public interface IContainmentService
{
    Task<ContainmentCaseDto> OpenAsync(OpenContainmentRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ContainmentCaseDto>> ListAsync(bool openOnly, CancellationToken cancellationToken = default);
    Task<ContainmentCaseDto> GetAsync(Guid caseId, CancellationToken cancellationToken = default);
    Task<ContainmentCaseDto> AddActionAsync(Guid caseId, AddContainmentActionRequest request, CancellationToken cancellationToken = default);
    Task<ContainmentCaseDto> CompleteActionAsync(Guid caseId, Guid actionId, CompleteContainmentActionRequest request, CancellationToken cancellationToken = default);
    Task<ContainmentCaseDto> CloseAsync(Guid caseId, CloseContainmentRequest request, CancellationToken cancellationToken = default);
}

/// <summary>
/// Containment cases. Completing a "block lot" action blocks the lot of the case in stock; completing a "hold order"
/// action puts the production order of the case on hold. The other actions are checklist items.
/// </summary>
internal sealed class ContainmentService(IApplicationDbContext db, IAccessGuard guard, IAuditTrail audit, IClock clock) : IContainmentService
{
    public async Task<ContainmentCaseDto> OpenAsync(OpenContainmentRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Containment.Manage, cancellationToken);
        var now = clock.UtcNow;
        var number = "CNT-" + now.ToString("yyMMddHHmmss") + "-" + Guid.NewGuid().ToString("N")[..4].ToUpperInvariant();
        var containment = new ContainmentCase(
            number, request.Title, request.Reason, request.MaterialCode, request.LotNumber, request.ProductionOrderNumber, guard.ActorName, now);

        // suggested actions for what the case points at
        if (containment.LotNumber is not null)
        {
            containment.AddAction(ContainmentActionKind.BlockLot, $"Block lot {containment.LotNumber} in stock", null, now.AddHours(4));
        }
        if (containment.ProductionOrderNumber is not null)
        {
            containment.AddAction(ContainmentActionKind.HoldOrder, $"Put order {containment.ProductionOrderNumber} on hold", null, now.AddHours(4));
        }
        db.ContainmentCases.Add(containment);
        foreach (var action in containment.Actions)
        {
            db.ContainmentActions.Add(action);
        }
        audit.Record(AuditAction.BusinessEvent, nameof(ContainmentCase), containment.Id.ToString(), $"Containment case {containment.Number} opened: {containment.Title}");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(containment, containment.Actions, now);
    }

    public async Task<IReadOnlyList<ContainmentCaseDto>> ListAsync(bool openOnly, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Containment.Read, cancellationToken);
        var now = clock.UtcNow;
        var query = db.ContainmentCases.AsNoTracking();
        if (openOnly)
        {
            query = query.Where(containment => containment.Status != ContainmentStatus.Closed);
        }
        var cases = await query.OrderByDescending(containment => containment.OpenedAtUtc).Take(200).ToListAsync(cancellationToken);
        var caseIds = cases.Select(containment => containment.Id).ToList();
        var actions = await db.ContainmentActions.AsNoTracking().Where(action => caseIds.Contains(action.CaseId)).ToListAsync(cancellationToken);
        return cases.Select(containment => ToDto(containment, actions.Where(action => action.CaseId == containment.Id).ToList(), now)).ToList();
    }

    public async Task<ContainmentCaseDto> GetAsync(Guid caseId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Containment.Read, cancellationToken);
        var containment = await LoadAsync(caseId, cancellationToken);
        var actions = await ActionsAsync(caseId, cancellationToken);
        return ToDto(containment, actions, clock.UtcNow);
    }

    public async Task<ContainmentCaseDto> AddActionAsync(Guid caseId, AddContainmentActionRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Containment.Manage, cancellationToken);
        var containment = await LoadAsync(caseId, cancellationToken);
        var action = containment.AddAction(request.Kind, request.Description, request.AssignedTo, request.DueAtUtc);
        db.ContainmentActions.Add(action);
        audit.Record(AuditAction.BusinessEvent, nameof(ContainmentCase), containment.Id.ToString(), $"Case {containment.Number}: action added ({request.Kind})");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(containment, await ActionsAsync(caseId, cancellationToken), clock.UtcNow);
    }

    public async Task<ContainmentCaseDto> CompleteActionAsync(
        Guid caseId, Guid actionId, CompleteContainmentActionRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Containment.Execute, cancellationToken);
        var now = clock.UtcNow;
        var containment = await LoadAsync(caseId, cancellationToken);
        var actions = await ActionsAsync(caseId, cancellationToken);
        var action = actions.FirstOrDefault(existing => existing.Id == actionId) ?? throw new NotFoundException("Action", actionId);
        if (containment.Status == ContainmentStatus.Closed)
        {
            throw new ConflictException($"Case {containment.Number} is closed.");
        }
        var effect = await ApplyEffectAsync(containment, action, now, cancellationToken);
        action.Complete(guard.ActorName, string.IsNullOrWhiteSpace(request.ResultNote) ? effect : request.ResultNote, now);
        containment.RefreshStatus(actions);
        audit.Record(AuditAction.BusinessEvent, nameof(ContainmentCase), containment.Id.ToString(),
            $"Case {containment.Number}: {action.Kind} done" + (effect is null ? string.Empty : $" ({effect})"));
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(containment, actions, now);
    }

    public async Task<ContainmentCaseDto> CloseAsync(Guid caseId, CloseContainmentRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Containment.Manage, cancellationToken);
        var now = clock.UtcNow;
        var containment = await LoadAsync(caseId, cancellationToken);
        var actions = await ActionsAsync(caseId, cancellationToken);
        containment.Close(guard.ActorName, request.Note, actions, now);
        audit.Record(AuditAction.BusinessEvent, nameof(ContainmentCase), containment.Id.ToString(), $"Containment case {containment.Number} closed");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(containment, actions, now);
    }

    // ---- helpers ----------------------------------------------------------------------------------

    private async Task<string?> ApplyEffectAsync(ContainmentCase containment, ContainmentAction action, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (action.Kind == ContainmentActionKind.BlockLot && containment.LotNumber is not null)
        {
            var lots = db.MaterialLots.Where(lot => lot.LotNumber == containment.LotNumber);
            if (containment.MaterialCode is not null)
            {
                var materialId = await db.Materials.Where(material => material.Code == containment.MaterialCode).Select(material => (Guid?)material.Id).FirstOrDefaultAsync(cancellationToken);
                lots = lots.Where(lot => lot.MaterialId == materialId);
            }
            var matching = await lots.ToListAsync(cancellationToken);
            if (matching.Count == 0)
            {
                throw new ConflictException($"Lot {containment.LotNumber} was not found; correct the case or complete the action by hand.");
            }
            if (matching.Count > 1)
            {
                throw new ConflictException($"Several materials have lot {containment.LotNumber}; enter the material code in the case.");
            }
            var lot = matching[0];
            if (lot.Status == LotStatus.Blocked)
            {
                return $"lot {lot.LotNumber} was already blocked";
            }
            lot.ChangeStatus(LotStatus.Blocked, $"Containment {containment.Number}: {containment.Title}", now, guard.ActorName);
            return $"lot {lot.LotNumber} blocked";
        }
        if (action.Kind == ContainmentActionKind.HoldOrder && containment.ProductionOrderNumber is not null)
        {
            var order = await db.ProductionOrders.FirstOrDefaultAsync(existing => existing.Number == containment.ProductionOrderNumber, cancellationToken)
                ?? throw new ConflictException($"Order {containment.ProductionOrderNumber} was not found.");
            if (order.Status == MES.Domain.Production.OrderStatus.OnHold)
            {
                return $"order {order.Number} was already on hold";
            }
            order.Hold($"Containment {containment.Number}: {containment.Title}", now, guard.ActorName);
            return $"order {order.Number} put on hold";
        }
        return null;
    }

    private async Task<ContainmentCase> LoadAsync(Guid caseId, CancellationToken cancellationToken) =>
        await db.ContainmentCases.FirstOrDefaultAsync(containment => containment.Id == caseId, cancellationToken)
            ?? throw new NotFoundException("Containment case", caseId);

    private Task<List<ContainmentAction>> ActionsAsync(Guid caseId, CancellationToken cancellationToken) =>
        db.ContainmentActions.Where(action => action.CaseId == caseId).OrderBy(action => action.CreatedAtUtc).ToListAsync(cancellationToken);

    private static ContainmentCaseDto ToDto(ContainmentCase containment, IReadOnlyCollection<ContainmentAction> actions, DateTimeOffset now) => new(
        containment.Id, containment.Number, containment.Title, containment.Reason, containment.MaterialCode, containment.LotNumber,
        containment.ProductionOrderNumber, containment.Status, containment.OpenedBy, containment.OpenedAtUtc, containment.ClosedBy,
        containment.ClosedAtUtc, containment.ClosingNote,
        actions.Select(action => new ContainmentActionDto(
            action.Id, action.Kind, action.Description, action.AssignedTo, action.DueAtUtc, action.IsDone, action.IsOverdue(now),
            action.CompletedBy, action.CompletedAtUtc, action.ResultNote)).ToList());
}
