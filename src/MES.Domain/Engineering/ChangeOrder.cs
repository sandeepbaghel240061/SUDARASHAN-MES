using MES.Domain.Common;

namespace MES.Domain.Engineering;

public enum ChangeOrderStatus
{
    Draft = 1,
    InReview = 2,
    Approved = 3,
    Implemented = 4,
    Rejected = 5,
    Cancelled = 6,
}

public enum ChangeReason
{
    DesignChange = 1,
    CostReduction = 2,
    QualityIssue = 3,
    SupplierChange = 4,
    Regulatory = 5,
    CustomerRequest = 6,
    ProcessImprovement = 7,
    Other = 8,
}

public enum ChangePriority
{
    Low = 1,
    Medium = 2,
    High = 3,
    Critical = 4,
}

/// <summary>What happens to existing stock and work in progress built to the old definition.</summary>
public enum StockDisposition
{
    NotApplicable = 1,
    UseUp = 2,
    Rework = 3,
    Scrap = 4,
    ReturnToSupplier = 5,
}

public enum ChangeObjectType
{
    BomRevision = 1,
    RoutingRevision = 2,
}

public enum ApprovalDecision
{
    Pending = 1,
    Approved = 2,
    Rejected = 3,
}

/// <summary>
/// Engineering change order (ECO). It groups the new BOM and routing revisions of one change and takes them through
/// a multi-step approval. Implementing an approved ECO releases all its revisions together, effective on the same
/// date, and issues the engineering change notice (ECN) that informs production.
/// <para>Draft → In review → Approved → Implemented; In review → Rejected | back to Draft (rework);
/// Draft / In review / Approved → Cancelled.</para>
/// </summary>
public class ChangeOrder : TenantEntity
{
    private readonly List<ChangeOrderItem> _items = [];
    private readonly List<ChangeOrderApproval> _approvals = [];

    private ChangeOrder() { }

    public ChangeOrder(
        string number,
        string title,
        string? description,
        ChangeReason reason,
        ChangePriority priority,
        string requestedBy)
    {
        Number = Guard.Code(number, "Change order number");
        RequestedBy = Guard.Required(requestedBy, "Requested by", 256);
        Status = ChangeOrderStatus.Draft;
        Update(title, description, reason, priority, null, null, StockDisposition.NotApplicable);
    }

    public string Number { get; private set; } = default!;
    public string Title { get; private set; } = default!;
    public string? Description { get; private set; }
    public ChangeReason Reason { get; private set; }
    public ChangePriority Priority { get; private set; }
    public ChangeOrderStatus Status { get; private set; }
    public string RequestedBy { get; private set; } = default!;
    /// <summary>Date from which the changed revisions apply; blank means when implemented.</summary>
    public DateTimeOffset? PlannedEffectiveDate { get; private set; }
    public string? ImpactAssessment { get; private set; }
    public StockDisposition Disposition { get; private set; }
    public string? SubmittedBy { get; private set; }
    public DateTimeOffset? SubmittedAtUtc { get; private set; }
    public string? ClosedBy { get; private set; }
    public DateTimeOffset? ClosedAtUtc { get; private set; }
    public string? ClosingComment { get; private set; }
    public string? ImplementedBy { get; private set; }
    public DateTimeOffset? ImplementedAtUtc { get; private set; }
    public DateTimeOffset? EffectiveFrom { get; private set; }
    /// <summary>Engineering change notice number, issued on implementation.</summary>
    public string? NoticeNumber { get; private set; }
    public string? NoticeText { get; private set; }

    public IReadOnlyCollection<ChangeOrderItem> Items => _items;
    public IReadOnlyCollection<ChangeOrderApproval> Approvals => _approvals;

    private void EnsureDraft()
    {
        if (Status != ChangeOrderStatus.Draft)
        {
            throw new DomainException($"Change order {Number} is {Status}; only Draft change orders can be changed.");
        }
    }

    public void Update(
        string title,
        string? description,
        ChangeReason reason,
        ChangePriority priority,
        DateTimeOffset? plannedEffectiveDate,
        string? impactAssessment,
        StockDisposition disposition)
    {
        EnsureDraft();
        Title = Guard.Required(title, "Title");
        Description = Guard.Optional(description, "Description", 4000);
        Reason = reason;
        Priority = priority;
        PlannedEffectiveDate = plannedEffectiveDate;
        ImpactAssessment = Guard.Optional(impactAssessment, "Impact assessment", 4000);
        Disposition = disposition;
    }

    public ChangeOrderItem AddItem(
        ChangeObjectType type,
        Guid objectId,
        Guid revisionId,
        string label,
        string? description)
    {
        EnsureDraft();
        if (_items.Any(changeOrderItem => changeOrderItem.RevisionId == revisionId))
        {
            throw new DomainException("This revision is already part of the change order.");
        }
        var item = new ChangeOrderItem(Id, type, objectId, revisionId, label, description);
        _items.Add(item);
        return item;
    }

    public ChangeOrderItem RemoveItem(Guid itemId)
    {
        EnsureDraft();
        var item = _items.FirstOrDefault(changeOrderItem => changeOrderItem.Id == itemId)
            ?? throw new DomainException("Item not found on this change order.");
        _items.Remove(item);
        return item;
    }

    public ChangeOrderApproval AddApprovalStep(string stepName)
    {
        EnsureDraft();
        var name = Guard.Required(stepName, "Approval step", 100);
        if (_approvals.Any(changeOrderApproval => string.Equals(
            changeOrderApproval.StepName,
            name,
            StringComparison.OrdinalIgnoreCase)))
        {
            throw new DomainException($"Approval step '{name}' already exists.");
        }
        var step = new ChangeOrderApproval(
            Id,
            _approvals.Count == 0 ? 1 : _approvals.Max(changeOrderApproval => changeOrderApproval.Sequence) + 1,
            name);
        _approvals.Add(step);
        return step;
    }

    public void RemoveApprovalStep(Guid stepId)
    {
        EnsureDraft();
        var step = _approvals.FirstOrDefault(changeOrderApproval => changeOrderApproval.Id == stepId)
            ?? throw new DomainException("Approval step not found.");
        _approvals.Remove(step);
        var nextItemNumber = 1;
        foreach (var changeOrderApproval in _approvals.OrderBy(changeOrderApproval => changeOrderApproval.Sequence))
        {
            changeOrderApproval.Resequence(nextItemNumber++);
        }
    }

    public void Submit(string submitter, DateTimeOffset now)
    {
        EnsureDraft();
        if (_items.Count == 0)
        {
            throw new DomainException("Add at least one BOM or routing revision before submitting.");
        }
        if (_approvals.Count == 0)
        {
            throw new DomainException("Add at least one approval step before submitting.");
        }
        if (string.IsNullOrWhiteSpace(Description))
        {
            throw new DomainException("Describe the change before submitting.");
        }
        SubmittedBy = Guard.Required(submitter, "Submitter");
        SubmittedAtUtc = now;
        foreach (var changeOrderApproval in _approvals)
        {
            changeOrderApproval.Reset();
        }
        Status = ChangeOrderStatus.InReview;
    }

    /// <summary>The next step waiting for a decision (steps are decided in sequence).</summary>
    public ChangeOrderApproval? CurrentStep => _approvals
        .Where(changeOrderApproval => changeOrderApproval.Decision == ApprovalDecision.Pending)
        .OrderBy(changeOrderApproval => changeOrderApproval.Sequence)
        .FirstOrDefault();

    /// <summary>Records approval of the current step. Returns true when the whole change order is now approved.</summary>
    public bool Approve(string approver, DateTimeOffset now, string? comment)
    {
        var step = DecisionStep(approver);
        if (_approvals.Any(changeOrderApproval => changeOrderApproval.Decision == ApprovalDecision.Approved
            && string.Equals(changeOrderApproval.DecidedBy, approver, StringComparison.OrdinalIgnoreCase)))
        {
            throw new DomainException(
                "Segregation of duties: one person cannot approve two steps of the same change order.");
        }
        step.Decide(ApprovalDecision.Approved, approver, now, comment);
        if (CurrentStep is not null)
        {
            return false;
        }
        Status = ChangeOrderStatus.Approved;
        return true;
    }

    /// <summary>Rejects the change order for good. The caller returns its revisions to Draft and detaches them.</summary>
    public void Reject(string approver, DateTimeOffset now, string comment)
    {
        var step = DecisionStep(approver);
        step.Decide(ApprovalDecision.Rejected, approver, now, Guard.Required(comment, "Rejection reason", 1000));
        Close(ChangeOrderStatus.Rejected, approver, now, comment);
    }

    /// <summary>Sends the change order back to Draft so the requester can rework it; earlier decisions are cleared.</summary>
    public void ReturnForRework(string approver, DateTimeOffset now, string comment)
    {
        var step = DecisionStep(approver);
        step.Decide(ApprovalDecision.Rejected, approver, now, Guard.Required(comment, "Reason", 1000));
        ClosingComment = comment;
        Status = ChangeOrderStatus.Draft;
        SubmittedBy = null;
        SubmittedAtUtc = null;
    }

    private ChangeOrderApproval DecisionStep(string approver)
    {
        if (Status != ChangeOrderStatus.InReview)
        {
            throw new DomainException(
                $"Change order {Number} is {Status}; only change orders In review can be decided.");
        }
        if (string.Equals(approver, SubmittedBy, StringComparison.OrdinalIgnoreCase)
            || string.Equals(approver, RequestedBy, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException(
                "Segregation of duties: the requester or submitter of a change order cannot approve or reject it.");
        }
        return CurrentStep ?? throw new DomainException("No approval step is waiting for a decision.");
    }

    public void Implement(string implementer, DateTimeOffset now, string noticeNumber, string? noticeText)
    {
        if (Status != ChangeOrderStatus.Approved)
        {
            throw new DomainException(
                $"Change order {Number} is {Status}; only Approved change orders can be implemented.");
        }
        if (string.Equals(implementer, SubmittedBy, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("Segregation of duties: the submitter of a change order cannot implement it.");
        }
        ImplementedBy = implementer;
        ImplementedAtUtc = now;
        EffectiveFrom = PlannedEffectiveDate is { } planned && planned > now ? planned : now;
        NoticeNumber = Guard.Code(noticeNumber, "Notice number");
        NoticeText = Guard.Optional(noticeText, "Notice text", 4000);
        Status = ChangeOrderStatus.Implemented;
    }

    public void Cancel(string actor, DateTimeOffset now, string reason)
    {
        if (Status is not (ChangeOrderStatus.Draft or ChangeOrderStatus.InReview or ChangeOrderStatus.Approved))
        {
            throw new DomainException($"Change order {Number} is {Status} and can no longer be cancelled.");
        }
        Close(ChangeOrderStatus.Cancelled, actor, now, Guard.Required(reason, "Cancellation reason", 1000));
    }

    private void Close(ChangeOrderStatus status, string actor, DateTimeOffset now, string comment)
    {
        Status = status;
        ClosedBy = actor;
        ClosedAtUtc = now;
        ClosingComment = comment;
    }
}

/// <summary>A BOM or routing revision changed by the change order.</summary>
public class ChangeOrderItem : Entity
{
    private ChangeOrderItem() { }

    internal ChangeOrderItem(
        Guid changeOrderId,
        ChangeObjectType type,
        Guid objectId,
        Guid revisionId,
        string label,
        string? description)
    {
        ChangeOrderId = changeOrderId;
        ObjectType = type;
        ObjectId = objectId;
        RevisionId = revisionId;
        Label = Guard.Required(label, "Label", 300);
        Description = Guard.Optional(description, "Description", 1000);
    }

    public Guid ChangeOrderId { get; private set; }
    public ChangeObjectType ObjectType { get; private set; }
    /// <summary>The BOM or routing id.</summary>
    public Guid ObjectId { get; private set; }
    public Guid RevisionId { get; private set; }
    public string Label { get; private set; } = default!;
    public string? Description { get; private set; }
}

public class ChangeOrderApproval : Entity
{
    private ChangeOrderApproval() { }

    internal ChangeOrderApproval(Guid changeOrderId, int sequence, string stepName)
    {
        ChangeOrderId = changeOrderId;
        Sequence = sequence;
        StepName = stepName;
        Decision = ApprovalDecision.Pending;
    }

    public Guid ChangeOrderId { get; private set; }
    public int Sequence { get; private set; }
    public string StepName { get; private set; } = default!;
    public ApprovalDecision Decision { get; private set; }
    public string? DecidedBy { get; private set; }
    public DateTimeOffset? DecidedAtUtc { get; private set; }
    public string? Comment { get; private set; }

    internal void Resequence(int sequence) => Sequence = sequence;

    internal void Reset()
    {
        Decision = ApprovalDecision.Pending;
        DecidedBy = null;
        DecidedAtUtc = null;
        Comment = null;
    }

    internal void Decide(ApprovalDecision decision, string by, DateTimeOffset now, string? comment)
    {
        Decision = decision;
        DecidedBy = by;
        DecidedAtUtc = now;
        Comment = Guard.Optional(comment, "Comment", 1000);
    }
}
