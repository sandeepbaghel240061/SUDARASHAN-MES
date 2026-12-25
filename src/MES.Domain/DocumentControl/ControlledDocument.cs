using MES.Domain.Common;

namespace MES.Domain.DocumentControl;

public enum DocumentCategory
{
    StandardOperatingProcedure = 1,
    WorkInstruction = 2,
    Specification = 3,
    Drawing = 4,
    Policy = 5,
    Form = 6,
    Other = 7,
}

public enum DocumentRevisionStatus
{
    Draft = 1,
    InReview = 2,
    /// <summary>Approved and in force. A document has at most one effective revision.</summary>
    Effective = 3,
    /// <summary>Replaced by a newer effective revision.</summary>
    Superseded = 4,
    /// <summary>Withdrawn without a replacement.</summary>
    Obsolete = 5,
}

/// <summary>
/// A controlled document (procedure, work instruction, specification, drawing): numbered revisions that go
/// draft, review, effective, with the author never approving their own revision, one revision in force at a time,
/// an optional periodic review date and optional read-and-understood acknowledgement by users.
/// </summary>
public class ControlledDocument : TenantEntity
{
    private readonly List<DocumentRevision> revisions = [];

    private ControlledDocument() { }

    public ControlledDocument(string code, string title, DocumentCategory category, string ownerName, bool requiresAcknowledgement, int? reviewIntervalMonths)
    {
        Code = Guard.Code(code, "Document code");
        Title = Guard.Required(title, "Title", 200);
        Category = category;
        OwnerName = Guard.Required(ownerName, "Owner", 256);
        RequiresAcknowledgement = requiresAcknowledgement;
        if (reviewIntervalMonths is < 1 or > 120)
        {
            throw new DomainException("The review interval must be between 1 and 120 months.");
        }
        ReviewIntervalMonths = reviewIntervalMonths;
    }

    public string Code { get; private set; } = default!;
    public string Title { get; private set; } = default!;
    public DocumentCategory Category { get; private set; }
    public string OwnerName { get; private set; } = default!;

    /// <summary>When true, users must confirm that they read and understood the effective revision.</summary>
    public bool RequiresAcknowledgement { get; private set; }
    public int? ReviewIntervalMonths { get; private set; }
    public bool IsObsolete { get; private set; }

    public IReadOnlyList<DocumentRevision> Revisions => revisions;

    public DocumentRevision? EffectiveRevision => revisions.FirstOrDefault(revision => revision.Status == DocumentRevisionStatus.Effective);

    /// <summary>The date by which the effective revision must be reviewed again, when a review interval is set.</summary>
    public DateTimeOffset? NextReviewDueUtc
        => ReviewIntervalMonths is { } months && EffectiveRevision?.EffectiveFromUtc is { } effectiveFrom ? effectiveFrom.AddMonths(months) : null;

    public DocumentRevision AddRevision(string contentReference, string changeSummary, string author, DateTimeOffset now)
    {
        if (IsObsolete)
        {
            throw new DomainException($"Document {Code} is obsolete.");
        }
        if (revisions.Any(revision => revision.Status is DocumentRevisionStatus.Draft or DocumentRevisionStatus.InReview))
        {
            throw new DomainException($"Document {Code} already has a revision in draft or review.");
        }
        var revision = new DocumentRevision(Id, revisions.Count == 0 ? 1 : revisions.Max(existing => existing.Number) + 1, contentReference, changeSummary, author, now);
        revisions.Add(revision);
        return revision;
    }

    public DocumentRevision Submit(int number)
    {
        var revision = GetRevision(number);
        revision.Submit();
        return revision;
    }

    /// <summary>Approves a revision under review. The author cannot approve their own revision.</summary>
    public DocumentRevision Approve(int number, string approver, DateTimeOffset now)
    {
        var revision = GetRevision(number);
        revision.Approve(approver, now);
        foreach (var other in revisions.Where(other => other != revision && other.Status == DocumentRevisionStatus.Effective))
        {
            other.Supersede();
        }
        return revision;
    }

    public DocumentRevision Reject(int number, string reason, string reviewer)
    {
        var revision = GetRevision(number);
        revision.Reject(reason, reviewer);
        return revision;
    }

    public void MakeObsolete(string reason, DateTimeOffset now)
    {
        Guard.Required(reason, "Reason", 500);
        if (IsObsolete)
        {
            throw new DomainException($"Document {Code} is already obsolete.");
        }
        foreach (var revision in revisions.Where(revision => revision.Status is DocumentRevisionStatus.Effective or DocumentRevisionStatus.Draft or DocumentRevisionStatus.InReview))
        {
            revision.MakeObsolete(reason.Trim(), now);
        }
        IsObsolete = true;
    }

    public DocumentRevision GetRevision(int number)
        => revisions.FirstOrDefault(revision => revision.Number == number)
            ?? throw new DomainException($"Document {Code} has no revision {number}.");
}

public class DocumentRevision : TenantEntity
{
    private DocumentRevision() { }

    internal DocumentRevision(Guid documentId, int number, string contentReference, string changeSummary, string author, DateTimeOffset now)
    {
        DocumentId = documentId;
        Number = number;
        ContentReference = Guard.Required(contentReference, "Content reference", 500);
        ChangeSummary = Guard.Required(changeSummary, "Change summary", 1000);
        Author = Guard.Required(author, "Author", 256);
        CreatedAtUtc = now;
        Status = DocumentRevisionStatus.Draft;
    }

    public Guid DocumentId { get; private set; }
    public int Number { get; private set; }

    /// <summary>Where the content lives: a file path, a link or a document-store id.</summary>
    public string ContentReference { get; private set; } = default!;
    public string ChangeSummary { get; private set; } = default!;
    public string Author { get; private set; } = default!;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DocumentRevisionStatus Status { get; private set; }
    public string? ApprovedBy { get; private set; }
    public DateTimeOffset? EffectiveFromUtc { get; private set; }
    public string? RejectionReason { get; private set; }
    public string? ObsoleteReason { get; private set; }

    internal void Submit()
    {
        if (Status != DocumentRevisionStatus.Draft)
        {
            throw new DomainException($"Revision {Number} is {Status}; only a draft can be sent to review.");
        }
        RejectionReason = null;
        Status = DocumentRevisionStatus.InReview;
    }

    internal void Approve(string approver, DateTimeOffset now)
    {
        if (Status != DocumentRevisionStatus.InReview)
        {
            throw new DomainException($"Revision {Number} is {Status}; only a revision in review can be approved.");
        }
        if (string.Equals(approver, Author, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("The author of a revision cannot approve it.");
        }
        ApprovedBy = approver;
        EffectiveFromUtc = now;
        Status = DocumentRevisionStatus.Effective;
    }

    internal void Reject(string reason, string reviewer)
    {
        if (Status != DocumentRevisionStatus.InReview)
        {
            throw new DomainException($"Revision {Number} is {Status}; only a revision in review can be rejected.");
        }
        if (string.Equals(reviewer, Author, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("The author of a revision cannot review it.");
        }
        RejectionReason = Guard.Required(reason, "Reason", 1000);
        Status = DocumentRevisionStatus.Draft;
    }

    internal void Supersede() => Status = DocumentRevisionStatus.Superseded;

    internal void MakeObsolete(string reason, DateTimeOffset now)
    {
        ObsoleteReason = reason;
        Status = DocumentRevisionStatus.Obsolete;
    }
}

/// <summary>A user's confirmation that they read and understood one revision of a document.</summary>
public class DocumentAcknowledgement : TenantEntity
{
    private DocumentAcknowledgement() { }

    public DocumentAcknowledgement(Guid documentId, Guid revisionId, int revisionNumber, string userName, DateTimeOffset now)
    {
        DocumentId = documentId;
        RevisionId = revisionId;
        RevisionNumber = revisionNumber;
        UserName = Guard.Required(userName, "User", 256);
        AcknowledgedAtUtc = now;
    }

    public Guid DocumentId { get; private set; }
    public Guid RevisionId { get; private set; }
    public int RevisionNumber { get; private set; }
    public string UserName { get; private set; } = default!;
    public DateTimeOffset AcknowledgedAtUtc { get; private set; }
}
