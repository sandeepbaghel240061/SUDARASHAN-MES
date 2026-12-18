using MES.Domain.Common;
using MES.Domain.MasterData;

namespace MES.Domain.Engineering;

/// <summary>
/// Domain service that keeps a change order and the revisions it controls consistent. All methods change both
/// sides in memory; the application service saves them in one transaction.
/// </summary>
public static class ChangeOrderCoordinator
{
    public static ChangeOrderItem AddBomRevision(ChangeOrder co, Bom bom, BomRevision revision, string? description)
    {
        if (revision.BomId != bom.Id) throw new DomainException("The revision does not belong to this BOM.");
        revision.AttachToChangeOrder(co.Id);
        return co.AddItem(ChangeObjectType.BomRevision, bom.Id, revision.Id, $"BOM {bom.Name} rev {revision.RevisionCode}", description);
    }

    public static ChangeOrderItem AddRoutingRevision(ChangeOrder co, Routing routing, RoutingRevision revision, string? description)
    {
        if (revision.RoutingId != routing.Id) throw new DomainException("The revision does not belong to this routing.");
        revision.AttachToChangeOrder(co.Id);
        return co.AddItem(ChangeObjectType.RoutingRevision, routing.Id, revision.Id, $"Routing {routing.Code} rev {revision.RevisionCode}", description);
    }

    public static void RemoveItem(ChangeOrder co, Guid itemId, ControlledRevision? revision)
    {
        var item = co.RemoveItem(itemId);
        if (revision is not null && revision.Id == item.RevisionId && revision.ChangeOrderId == co.Id) revision.DetachFromChangeOrder();
    }

    public static void Submit(ChangeOrder co, IReadOnlyCollection<ControlledRevision> revisions, string submitter, DateTimeOffset now)
    {
        EnsureComplete(co, revisions);
        co.Submit(submitter, now);
        foreach (var r in revisions) r.Submit(submitter, now, viaChangeOrder: true);
    }

    public static void ReturnForRework(ChangeOrder co, IReadOnlyCollection<ControlledRevision> revisions, string approver, DateTimeOffset now, string comment)
    {
        co.ReturnForRework(approver, now, comment);
        foreach (var r in revisions.Where(r => r.Status == RevisionStatus.InReview)) r.ReturnToDraft();
    }

    public static void Reject(ChangeOrder co, IReadOnlyCollection<ControlledRevision> revisions, string approver, DateTimeOffset now, string comment)
    {
        co.Reject(approver, now, comment);
        Release(revisions, co.Id);
    }

    public static void Cancel(ChangeOrder co, IReadOnlyCollection<ControlledRevision> revisions, string actor, DateTimeOffset now, string reason)
    {
        co.Cancel(actor, now, reason);
        Release(revisions, co.Id);
    }

    /// <summary>Approved → Implemented: releases every revision of the change order, effective on the same date.</summary>
    public static void Implement(ChangeOrder co, IReadOnlyCollection<(Bom Bom, BomRevision Revision)> boms, IReadOnlyCollection<(Routing Routing, RoutingRevision Revision)> routings,
        string implementer, DateTimeOffset now, string noticeNumber, string? noticeText)
    {
        EnsureComplete(co, [.. boms.Select(b => (ControlledRevision)b.Revision), .. routings.Select(r => (ControlledRevision)r.Revision)]);
        co.Implement(implementer, now, noticeNumber, noticeText);
        foreach (var (bom, rev) in boms) bom.ReleaseRevision(rev.Id, implementer, now, $"Implemented by change order {co.Number}", viaChangeOrder: true, co.EffectiveFrom);
        foreach (var (routing, rev) in routings) routing.ReleaseRevision(rev.Id, implementer, now, $"Implemented by change order {co.Number}", viaChangeOrder: true, co.EffectiveFrom);
    }

    private static void EnsureComplete(ChangeOrder co, IReadOnlyCollection<ControlledRevision> revisions)
    {
        if (revisions.Count != co.Items.Count || co.Items.Any(i => revisions.All(r => r.Id != i.RevisionId)))
            throw new DomainException("Every revision of the change order must be loaded.");
        if (revisions.Any(r => r.ChangeOrderId != co.Id)) throw new DomainException("A revision is not controlled by this change order.");
    }

    /// <summary>Hands revisions back to engineering: In review ones go back to Draft, and all are detached.</summary>
    private static void Release(IReadOnlyCollection<ControlledRevision> revisions, Guid changeOrderId)
    {
        foreach (var r in revisions.Where(r => r.ChangeOrderId == changeOrderId))
        {
            if (r.Status == RevisionStatus.InReview) r.ReturnToDraft();
            if (r.Status == RevisionStatus.Draft) r.DetachFromChangeOrder();
        }
    }
}
