using MES.Domain.Common;
using MES.Domain.MasterData;

namespace MES.Domain.Engineering;

/// <summary>
/// Domain service that keeps a change order and the revisions it controls consistent. All methods change both
/// sides in memory; the application service saves them in one transaction.
/// </summary>
public static class ChangeOrderCoordinator
{
    public static ChangeOrderItem AddBomRevision(
        ChangeOrder changeOrder,
        Bom bom,
        BomRevision revision,
        string? description)
    {
        if (revision.BomId != bom.Id)
        {
            throw new DomainException("The revision does not belong to this BOM.");
        }
        revision.AttachToChangeOrder(changeOrder.Id);
        return changeOrder.AddItem(
            ChangeObjectType.BomRevision,
            bom.Id,
            revision.Id,
            $"BOM {bom.Name} rev {revision.RevisionCode}",
            description);
    }

    public static ChangeOrderItem AddRoutingRevision(
        ChangeOrder changeOrder,
        Routing routing,
        RoutingRevision revision,
        string? description)
    {
        if (revision.RoutingId != routing.Id)
        {
            throw new DomainException("The revision does not belong to this routing.");
        }
        revision.AttachToChangeOrder(changeOrder.Id);
        return changeOrder.AddItem(
            ChangeObjectType.RoutingRevision,
            routing.Id,
            revision.Id,
            $"Routing {routing.Code} rev {revision.RevisionCode}",
            description);
    }

    public static void RemoveItem(ChangeOrder changeOrder, Guid itemId, ControlledRevision? revision)
    {
        var item = changeOrder.RemoveItem(itemId);
        if (revision is not null && revision.Id == item.RevisionId && revision.ChangeOrderId == changeOrder.Id)
        {
            revision.DetachFromChangeOrder();
        }
    }

    public static void Submit(
        ChangeOrder changeOrder,
        IReadOnlyCollection<ControlledRevision> revisions,
        string submitter,
        DateTimeOffset now)
    {
        EnsureComplete(changeOrder, revisions);
        changeOrder.Submit(submitter, now);
        foreach (var controlledRevision in revisions)
        {
            controlledRevision.Submit(submitter, now, viaChangeOrder: true);
        }
    }

    public static void ReturnForRework(
        ChangeOrder changeOrder,
        IReadOnlyCollection<ControlledRevision> revisions,
        string approver,
        DateTimeOffset now,
        string comment)
    {
        changeOrder.ReturnForRework(approver, now, comment);
        foreach (var controlledRevision in revisions.Where(
            controlledRevision => controlledRevision.Status == RevisionStatus.InReview))
        {
            controlledRevision.ReturnToDraft();
        }
    }

    public static void Reject(
        ChangeOrder changeOrder,
        IReadOnlyCollection<ControlledRevision> revisions,
        string approver,
        DateTimeOffset now,
        string comment)
    {
        changeOrder.Reject(approver, now, comment);
        Release(revisions, changeOrder.Id);
    }

    public static void Cancel(
        ChangeOrder changeOrder,
        IReadOnlyCollection<ControlledRevision> revisions,
        string actor,
        DateTimeOffset now,
        string reason)
    {
        changeOrder.Cancel(actor, now, reason);
        Release(revisions, changeOrder.Id);
    }

    /// <summary>Approved → Implemented: releases every revision of the change order, effective on the same date.</summary>
    public static void Implement(
        ChangeOrder changeOrder,
        IReadOnlyCollection<(Bom Bom, BomRevision Revision)> boms,
        IReadOnlyCollection<(Routing Routing, RoutingRevision Revision)> routings,
        string implementer,
        DateTimeOffset now,
        string noticeNumber,
        string? noticeText)
    {
        EnsureComplete(
            changeOrder,
            [
                .. boms.Select(bom => (ControlledRevision)bom.Revision),
                .. routings.Select(routing => (ControlledRevision)routing.Revision)]);
        changeOrder.Implement(implementer, now, noticeNumber, noticeText);
        foreach (var (bom, revision) in boms)
        {
            bom.ReleaseRevision(
                revision.Id,
                implementer,
                now,
                $"Implemented by change order {changeOrder.Number}",
                viaChangeOrder: true,
                changeOrder.EffectiveFrom);
        }
        foreach (var (routing, otherRevision) in routings)
        {
            routing.ReleaseRevision(
                otherRevision.Id,
                implementer,
                now,
                $"Implemented by change order {changeOrder.Number}",
                viaChangeOrder: true,
                changeOrder.EffectiveFrom);
        }
    }

    private static void EnsureComplete(ChangeOrder changeOrder, IReadOnlyCollection<ControlledRevision> revisions)
    {
        if (revisions.Count != changeOrder.Items.Count
            || changeOrder.Items.Any(
                changeOrderItem => revisions.All(
                    controlledRevision => controlledRevision.Id != changeOrderItem.RevisionId)))
        {
            throw new DomainException("Every revision of the change order must be loaded.");
        }
        if (revisions.Any(controlledRevision => controlledRevision.ChangeOrderId != changeOrder.Id))
        {
            throw new DomainException("A revision is not controlled by this change order.");
        }
    }

    /// <summary>Hands revisions back to engineering: In review ones go back to Draft, and all are detached.</summary>
    private static void Release(IReadOnlyCollection<ControlledRevision> revisions, Guid changeOrderId)
    {
        foreach (var controlledRevision in revisions.Where(
            controlledRevision => controlledRevision.ChangeOrderId == changeOrderId))
        {
            if (controlledRevision.Status == RevisionStatus.InReview)
            {
                controlledRevision.ReturnToDraft();
            }
            if (controlledRevision.Status == RevisionStatus.Draft)
            {
                controlledRevision.DetachFromChangeOrder();
            }
        }
    }
}
