using MES.Domain.Common;

namespace MES.Domain.Pharmaceutical;

/// <summary>One thing the reviewer must look at before a batch can be released.</summary>
public class BatchReviewItem : Entity
{
    private BatchReviewItem() { }

    internal BatchReviewItem(
        Guid batchRecordReviewId,
        BatchReviewItemKind kind,
        string description,
        string? referenceType,
        Guid? referenceId)
    {
        BatchRecordReviewId = batchRecordReviewId;
        Kind = kind;
        Description = Guard.Required(description, "Description", 500);
        ReferenceType = referenceType;
        ReferenceId = referenceId;
        // A problem found by the system starts as an exception; a checklist question starts open.
        Result = kind == BatchReviewItemKind.Exception ? BatchReviewItemResult.Exception : BatchReviewItemResult.Pending;
    }

    public Guid BatchRecordReviewId { get; private set; }
    public BatchReviewItemKind Kind { get; private set; }
    public string Description { get; private set; } = default!;

    /// <summary>For a system-found exception: the kind of record (Nonconformance, InspectionLot) and its id.</summary>
    public string? ReferenceType { get; private set; }
    public Guid? ReferenceId { get; private set; }

    public BatchReviewItemResult Result { get; private set; }
    public string? Comment { get; private set; }
    public string? ReviewedBy { get; private set; }
    public DateTimeOffset? ReviewedAtUtc { get; private set; }

    public bool IsSettled => Result is BatchReviewItemResult.Conforming or BatchReviewItemResult.Resolved;

    internal void Record(BatchReviewItemResult result, string? comment, DateTimeOffset now, string actor)
    {
        if (result == BatchReviewItemResult.Pending)
        {
            throw new DomainException("An item cannot be set back to pending.");
        }
        var cleanedComment = Guard.Optional(comment, "Comment", 1000);
        if (result is BatchReviewItemResult.Exception or BatchReviewItemResult.Resolved && cleanedComment is null)
        {
            throw new DomainException("Describe the problem, or how it was resolved.");
        }
        if (Kind == BatchReviewItemKind.Exception && result == BatchReviewItemResult.Conforming)
        {
            throw new DomainException("A problem found by the system must be resolved with an explanation, not marked conforming.");
        }
        Result = result;
        Comment = cleanedComment;
        ReviewedBy = Guard.Required(actor, "User", 256);
        ReviewedAtUtc = now;
    }
}

/// <summary>
/// Review of the batch record of one production order before the batch is released ("review by exception"). The
/// system lists what needs attention (open nonconformances and inspection lots without a usage decision) next to
/// the fixed checklist. Status: Open → ReadyForRelease → Released or Rejected. Releasing and rejecting are signed
/// electronically, and the person who releases must not be the one who did the review.
/// </summary>
public class BatchRecordReview : TenantEntity
{
    public static readonly string[] StandardChecklist =
    [
        "The batch record is complete, legible and signed at every step",
        "Materials and lots used match the bill of materials and are released",
        "Equipment and tools used were calibrated and qualified",
        "Process parameters stayed within their limits, deviations are explained",
        "Yield and scrap are reconciled within the allowed limits",
        "Labeling and packaging reconciliation is correct",
    ];

    private readonly List<BatchReviewItem> _items = [];

    private BatchRecordReview() { }

    public BatchRecordReview(string number, Guid productionOrderId, string orderNumber, string? batchNumber, string actor)
    {
        Number = Guard.Code(number, "Batch review number");
        if (productionOrderId == Guid.Empty)
        {
            throw new DomainException("A batch review needs a production order.");
        }
        ProductionOrderId = productionOrderId;
        OrderNumber = Guard.Required(orderNumber, "Order number", 50);
        BatchNumber = Guard.Optional(batchNumber, "Batch number", 100);
        OpenedBy = Guard.Required(actor, "User", 256);
        Status = BatchReviewStatus.Open;
        foreach (var question in StandardChecklist)
        {
            _items.Add(new BatchReviewItem(Id, BatchReviewItemKind.Checklist, question, null, null));
        }
    }

    public string Number { get; private set; } = default!;
    public Guid ProductionOrderId { get; private set; }
    public string OrderNumber { get; private set; } = default!;
    public string? BatchNumber { get; private set; }
    public BatchReviewStatus Status { get; private set; }
    public string OpenedBy { get; private set; } = default!;

    /// <summary>The person who did the review; they cannot release the batch.</summary>
    public string? ReviewedBy { get; private set; }
    public DateTimeOffset? ReviewCompletedAtUtc { get; private set; }
    public string? DecidedBy { get; private set; }
    public DateTimeOffset? DecidedAtUtc { get; private set; }
    public string? DecisionComment { get; private set; }
    public Guid? DecisionSignatureId { get; private set; }

    public IReadOnlyList<BatchReviewItem> Items => _items;

    public bool IsFinished => Status is BatchReviewStatus.Released or BatchReviewStatus.Rejected;

    /// <summary>Adds a system-found problem if it is not listed yet. Returns true when an item was added.</summary>
    public bool AddException(string description, string referenceType, Guid referenceId)
    {
        EnsureInReview();
        if (_items.Any(item => item.ReferenceType == referenceType && item.ReferenceId == referenceId))
        {
            return false;
        }
        _items.Add(new BatchReviewItem(Id, BatchReviewItemKind.Exception, description, referenceType, referenceId));
        BackToOpen();
        return true;
    }

    public BatchReviewItem AddManualItem(string description)
    {
        EnsureInReview();
        var item = new BatchReviewItem(Id, BatchReviewItemKind.Manual, description, null, null);
        _items.Add(item);
        BackToOpen();
        return item;
    }

    public void RecordItem(Guid itemId, BatchReviewItemResult result, string? comment, DateTimeOffset now, string actor)
    {
        EnsureInReview();
        var item = _items.FirstOrDefault(existing => existing.Id == itemId)
            ?? throw new DomainException("The review item does not exist.");
        item.Record(result, comment, now, actor);
        BackToOpen();
    }

    /// <summary>The reviewer states that every item is settled. The batch can then be released or rejected.</summary>
    public void CompleteReview(DateTimeOffset now, string actor)
    {
        EnsureInReview();
        var open = _items.Count(item => !item.IsSettled);
        if (open > 0)
        {
            throw new DomainException($"{open} review item(s) are still open or have an unresolved problem.");
        }
        // Several people may record items; the one who completes the review is the reviewer of record.
        ReviewedBy = actor;
        ReviewCompletedAtUtc = now;
        Status = BatchReviewStatus.ReadyForRelease;
    }

    /// <summary>Releases the batch. Needs a completed review and the signature of another person.</summary>
    public void Release(Guid signatureId, string? comment, DateTimeOffset now, string actor)
    {
        EnsureReadyForDecision(actor);
        Status = BatchReviewStatus.Released;
        Finish(signatureId, comment, now, actor);
    }

    public void Reject(Guid signatureId, string comment, DateTimeOffset now, string actor)
    {
        EnsureReadyForDecision(actor);
        if (string.IsNullOrWhiteSpace(comment))
        {
            throw new DomainException("Say why the batch is rejected.");
        }
        Status = BatchReviewStatus.Rejected;
        Finish(signatureId, comment, now, actor);
    }

    /// <summary>The content that is signed. If anything in it changes later, the signature's digest no longer matches.</summary>
    public string SignedContent()
    {
        var lines = _items
            .OrderBy(item => item.Description, StringComparer.Ordinal)
            .Select(item => $"{item.Kind}:{item.Description}:{item.Result}:{item.Comment}");
        return $"{Number}|{OrderNumber}|{BatchNumber}|{ReviewedBy}|{string.Join(";", lines)}";
    }

    private void Finish(Guid signatureId, string? comment, DateTimeOffset now, string actor)
    {
        DecisionSignatureId = signatureId;
        DecisionComment = Guard.Optional(comment, "Comment", 1000);
        DecidedBy = actor;
        DecidedAtUtc = now;
    }

    private void EnsureReadyForDecision(string actor)
    {
        if (Status != BatchReviewStatus.ReadyForRelease)
        {
            throw new DomainException($"Batch review {Number} is {Status}; complete the review first.");
        }
        var tookPartInReview = string.Equals(actor, ReviewedBy, StringComparison.OrdinalIgnoreCase)
            || _items.Any(item => string.Equals(actor, item.ReviewedBy, StringComparison.OrdinalIgnoreCase));
        if (tookPartInReview)
        {
            throw new DomainException("A person who took part in the review cannot also release or reject the batch.");
        }
    }

    private void EnsureInReview()
    {
        if (Status is not (BatchReviewStatus.Open or BatchReviewStatus.ReadyForRelease))
        {
            throw new DomainException($"Batch review {Number} is {Status} and cannot be changed.");
        }
    }

    /// <summary>A change after the review was completed means it must be completed again.</summary>
    private void BackToOpen()
    {
        if (Status == BatchReviewStatus.ReadyForRelease)
        {
            Status = BatchReviewStatus.Open;
            ReviewCompletedAtUtc = null;
        }
    }
}
