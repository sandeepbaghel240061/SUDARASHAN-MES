using MES.Domain.Common;
using MES.Domain.MasterData;

namespace MES.Domain.Engineering;

/// <summary>
/// Lifecycle shared by engineering revisions (BOM and routing revisions).
/// <para>Draft → In review → Released → Superseded | Obsolete; In review → Rejected | back to Draft.</para>
/// <para>Released revisions are immutable. Date effectivity: a revision applies from <see cref="EffectiveFrom"/>
/// (inclusive) until <see cref="EffectiveTo"/> (exclusive, open when null). A revision governed by an
/// engineering change order is released only by implementing that change order.</para>
/// </summary>
public abstract class ControlledRevision : Entity, IAuditable, IVersioned
{
    public string RevisionCode { get; protected set; } = default!;
    public string? ChangeDescription { get; protected set; }
    public RevisionStatus Status { get; protected set; } = RevisionStatus.Draft;
    public DateTimeOffset? EffectiveFrom { get; protected set; }
    public DateTimeOffset? EffectiveTo { get; protected set; }
    public string? SubmittedBy { get; protected set; }
    public DateTimeOffset? SubmittedAtUtc { get; protected set; }
    public string? ApprovedBy { get; protected set; }
    public DateTimeOffset? ApprovedAtUtc { get; protected set; }
    public string? ReviewComment { get; protected set; }
    /// <summary>The engineering change order that controls this revision, if any.</summary>
    public Guid? ChangeOrderId { get; protected set; }

    public DateTimeOffset CreatedAtUtc { get; set; }
    public string? CreatedBy { get; set; }
    public DateTimeOffset? ModifiedAtUtc { get; set; }
    public string? ModifiedBy { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();

    public bool IsEditable => Status == RevisionStatus.Draft;

    protected void InitRevision(string revisionCode, string? changeDescription, DateTimeOffset? effectiveFrom)
    {
        RevisionCode = Guard.Code(revisionCode, "Revision");
        ChangeDescription = Guard.Optional(changeDescription, "Change description", 1000);
        EffectiveFrom = effectiveFrom;
    }

    public void EnsureEditable()
    {
        if (Status != RevisionStatus.Draft)
        {
            throw new DomainException(
                $"Revision {RevisionCode} is {Status}. Only Draft revisions can be changed; create a new revision instead.");
        }
    }

    public void Edit(string? changeDescription, DateTimeOffset? effectiveFrom)
    {
        EnsureEditable();
        ChangeDescription = Guard.Optional(changeDescription, "Change description", 1000);
        EffectiveFrom = effectiveFrom;
    }

    /// <summary>True when the revision applies at the given instant (Released or Superseded, inside its date window).</summary>
    public bool IsEffectiveAt(DateTimeOffset at)
    {
        return Status is RevisionStatus.Released or RevisionStatus.Superseded
               && (EffectiveFrom is null || EffectiveFrom <= at)
               && (EffectiveTo is null || at < EffectiveTo);
    }

    internal void AttachToChangeOrder(Guid changeOrderId)
    {
        EnsureEditable();
        if (ChangeOrderId is { } existing && existing != changeOrderId)
        {
            throw new DomainException($"Revision {RevisionCode} is already controlled by another change order.");
        }
        ChangeOrderId = changeOrderId;
    }

    internal void DetachFromChangeOrder()
    {
        EnsureEditable();
        ChangeOrderId = null;
    }

    public void Submit(string submitter, DateTimeOffset now, bool viaChangeOrder = false)
    {
        if (Status != RevisionStatus.Draft)
        {
            throw new DomainException($"Only Draft revisions can be submitted; {RevisionCode} is {Status}.");
        }
        if (ChangeOrderId is not null && !viaChangeOrder)
        {
            throw new DomainException(
                $"Revision {RevisionCode} is controlled by a change order. Submit the change order instead.");
        }
        if (string.IsNullOrWhiteSpace(ChangeDescription))
        {
            throw new DomainException("Describe the change before submitting the revision for review.");
        }
        SubmittedBy = Guard.Required(submitter, "Submitter");
        SubmittedAtUtc = now;
        Status = RevisionStatus.InReview;
    }

    /// <summary>Approve and release. The caller (aggregate) supersedes the previously effective revision.</summary>
    internal void Release(
        string approver,
        DateTimeOffset now,
        string? comment,
        bool viaChangeOrder,
        DateTimeOffset? effectiveFrom = null)
    {
        if (Status != RevisionStatus.InReview)
        {
            throw new DomainException($"Only revisions In review can be released; {RevisionCode} is {Status}.");
        }
        if (ChangeOrderId is not null && !viaChangeOrder)
        {
            throw new DomainException(
                $"Revision {RevisionCode} is controlled by a change order. It is released when the change order is implemented.");
        }
        if (string.Equals(approver, SubmittedBy, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("Segregation of duties: the person who submitted a revision cannot approve it.");
        }
        ApprovedBy = approver;
        ApprovedAtUtc = now;
        ReviewComment = Guard.Optional(comment, "Comment", 1000);
        if (effectiveFrom is not null)
        {
            EffectiveFrom = effectiveFrom;
        }
        EffectiveFrom ??= now;
        Status = RevisionStatus.Released;
    }

    public void Reject(string reviewer, DateTimeOffset now, string comment, bool viaChangeOrder = false)
    {
        if (Status != RevisionStatus.InReview)
        {
            throw new DomainException($"Only revisions In review can be rejected; {RevisionCode} is {Status}.");
        }
        if (ChangeOrderId is not null && !viaChangeOrder)
        {
            throw new DomainException(
                $"Revision {RevisionCode} is controlled by a change order. Reject the change order instead.");
        }
        if (string.Equals(reviewer, SubmittedBy, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("Segregation of duties: the person who submitted a revision cannot review it.");
        }
        ReviewComment = Guard.Required(comment, "Rejection reason", 1000);
        ApprovedBy = reviewer;
        ApprovedAtUtc = now;
        Status = RevisionStatus.Rejected;
    }

    /// <summary>Sends an In review revision back to Draft (e.g. its change order was returned for rework).</summary>
    internal void ReturnToDraft()
    {
        if (Status != RevisionStatus.InReview)
        {
            throw new DomainException(
                $"Only revisions In review can be returned to Draft; {RevisionCode} is {Status}.");
        }
        Status = RevisionStatus.Draft;
        SubmittedBy = null;
        SubmittedAtUtc = null;
    }

    internal void Supersede(DateTimeOffset effectiveTo)
    {
        Status = RevisionStatus.Superseded;
        EffectiveTo = effectiveTo;
    }

    public void MakeObsolete(DateTimeOffset now)
    {
        if (Status is not (RevisionStatus.Released or RevisionStatus.Superseded))
        {
            throw new DomainException(
                $"Only Released or Superseded revisions can be made obsolete; {RevisionCode} is {Status}.");
        }
        Status = RevisionStatus.Obsolete;
        EffectiveTo ??= now;
    }
}

/// <summary>Helpers shared by aggregates that own <see cref="ControlledRevision"/>s.</summary>
public static class RevisionRules
{
    /// <summary>Picks the revision effective at an instant; the most recent EffectiveFrom wins when windows overlap.</summary>
    public static T? EffectiveAt<T>(IEnumerable<T> revisions, DateTimeOffset at) where T : ControlledRevision
    {
        return revisions
            .Where(revision => revision.IsEffectiveAt(at))
            .OrderByDescending(revision => revision.EffectiveFrom ?? DateTimeOffset.MinValue)
            .FirstOrDefault();
    }

    public static void EnsureCanAdd<T>(
        IEnumerable<T> revisions,
        string revisionCode,
        string owner) where T : ControlledRevision
    {
        var list = revisions.ToList();
        var code = Guard.Code(revisionCode, "Revision");
        if (list.Any(item => item.RevisionCode == code))
        {
            throw new DomainException($"{owner} already has revision {code}.");
        }
        if (list.Any(item => item.Status is RevisionStatus.Draft or RevisionStatus.InReview))
        {
            throw new DomainException($"{owner} already has a revision in Draft or In review. Finish it first.");
        }
    }

    /// <summary>
    /// Releases a revision and closes the window of the revision that was effective until then. A future-dated
    /// release keeps the current revision effective until the new one starts.
    /// </summary>
    public static void Release<T>(
        IEnumerable<T> revisions,
        T revision,
        string approver,
        DateTimeOffset now,
        string? comment,
        bool viaChangeOrder,
        DateTimeOffset? effectiveFrom)
        where T : ControlledRevision
    {
        var others = revisions
            .Where(existingRevision => existingRevision.Id != revision.Id
                && existingRevision.Status == RevisionStatus.Released)
            .ToList();
        revision.Release(approver, now, comment, viaChangeOrder, effectiveFrom);
        var start = revision.EffectiveFrom!.Value;
        foreach (var previous in others)
        {
            if (previous.EffectiveFrom is { } from && from >= start)
            {
                throw new DomainException(
                    $"Revision {previous.RevisionCode} is already released from {from:yyyy-MM-dd}; the new revision must start later.");
            }
            previous.Supersede(start);
        }
    }

    public static string NextCode(IEnumerable<string> existing)
    {
        var letters = existing
            .Where(revisionCode => revisionCode.Length == 1 && char.IsAsciiLetterUpper(revisionCode[0]))
            .Select(revisionCode => revisionCode[0])
            .ToList();
        if (letters.Count == 0)
        {
            return "A";
        }
        var max = letters.Max();
        return max == 'Z' ? "AA" : ((char)(max + 1)).ToString();
    }
}
