using MES.Domain.Common;

namespace MES.Domain.Automotive;

/// <summary>Which of the 18 PPAP elements a submission level requires.</summary>
public static class PpapRequirements
{
    public static IReadOnlyList<PpapElementType> AllElements { get; } = Enum.GetValues<PpapElementType>();

    /// <summary>
    /// The elements the supplier must submit at a level. Level 1 is the warrant only. Level 2 adds samples and
    /// limited data. Levels 3 and 5 need everything. Level 4 is whatever the customer asks for, so only the warrant is
    /// fixed and the customer's list is added as optional elements.
    /// </summary>
    public static IReadOnlySet<PpapElementType> RequiredAt(PpapSubmissionLevel level)
    {
        switch (level)
        {
            case PpapSubmissionLevel.Level1:
            case PpapSubmissionLevel.Level4:
                return new HashSet<PpapElementType> { PpapElementType.PartSubmissionWarrant };
            case PpapSubmissionLevel.Level2:
                return new HashSet<PpapElementType>
                {
                    PpapElementType.PartSubmissionWarrant,
                    PpapElementType.DesignRecords,
                    PpapElementType.EngineeringChangeDocuments,
                    PpapElementType.DimensionalResults,
                    PpapElementType.MaterialPerformanceTestResults,
                    PpapElementType.QualifiedLaboratoryDocumentation,
                    PpapElementType.AppearanceApprovalReport,
                    PpapElementType.SampleProducts,
                };
            default:
                return new HashSet<PpapElementType>(AllElements);
        }
    }
}

/// <summary>One element of a PPAP submission and where the evidence is.</summary>
public class PpapElement : Entity
{
    private PpapElement() { }

    internal PpapElement(Guid ppapSubmissionId, PpapElementType type, bool isRequired)
    {
        PpapSubmissionId = ppapSubmissionId;
        Type = type;
        IsRequired = isRequired;
        Status = PpapElementStatus.Pending;
    }

    public Guid PpapSubmissionId { get; private set; }
    public PpapElementType Type { get; private set; }
    public bool IsRequired { get; private set; }
    public PpapElementStatus Status { get; private set; }

    /// <summary>Where the evidence is kept (document number or link). The files themselves are not stored here.</summary>
    public string? Reference { get; private set; }
    public string? Comment { get; private set; }

    /// <summary>For the design and process FMEA elements: the released FMEA study that is the evidence.</summary>
    public Guid? FmeaStudyId { get; private set; }

    internal void Record(PpapElementStatus status, string? reference, string? comment, Guid? fmeaStudyId)
    {
        if (status == PpapElementStatus.Pending)
        {
            throw new DomainException("An element cannot be set back to pending; provide it or mark it not applicable.");
        }
        Comment = Guard.Optional(comment, "Comment", 1000);
        if (status == PpapElementStatus.NotApplicable)
        {
            if (Type == PpapElementType.PartSubmissionWarrant)
            {
                throw new DomainException("The part submission warrant is always required.");
            }
            if (Comment is null)
            {
                throw new DomainException("Say why the element does not apply.");
            }
        }
        if (status == PpapElementStatus.Provided && Guard.Optional(reference, "Reference", 500) is null && fmeaStudyId is null)
        {
            throw new DomainException($"Say where the evidence for '{Type}' is kept.");
        }
        if (fmeaStudyId is not null && Type is not (PpapElementType.DesignFmea or PpapElementType.ProcessFmea))
        {
            throw new DomainException("Only the design FMEA and process FMEA elements can link an FMEA study.");
        }
        Status = status;
        Reference = Guard.Optional(reference, "Reference", 500);
        FmeaStudyId = fmeaStudyId;
    }

    internal bool IsComplete =>
        Status is PpapElementStatus.Provided or PpapElementStatus.Accepted or PpapElementStatus.NotApplicable;
}

/// <summary>
/// A production part approval process (PPAP) submission for one product to one customer. Status: Draft →
/// Submitted → Approved, InterimApproved or Rejected. The 18 elements are created from the submission level.
/// The person who decides must not be the person who submitted.
/// </summary>
public class PpapSubmission : TenantEntity
{
    private readonly List<PpapElement> _elements = [];

    private PpapSubmission() { }

    public PpapSubmission(
        string number,
        Guid productId,
        Guid? customerId,
        string partRevision,
        PpapSubmissionLevel level,
        PpapReason reason,
        string? notes,
        string actor)
    {
        Number = Guard.Code(number, "PPAP number");
        if (productId == Guid.Empty)
        {
            throw new DomainException("A PPAP submission needs a product.");
        }
        ProductId = productId;
        CustomerId = customerId;
        PartRevision = Guard.Required(partRevision, "Part revision", 50);
        Level = level;
        Reason = reason;
        Notes = Guard.Optional(notes, "Notes", 1000);
        Status = PpapStatus.Draft;
        PreparedBy = Guard.Required(actor, "User", 256);

        var required = PpapRequirements.RequiredAt(level);
        foreach (var elementType in PpapRequirements.AllElements)
        {
            _elements.Add(new PpapElement(Id, elementType, required.Contains(elementType)));
        }
    }

    public string Number { get; private set; } = default!;
    public Guid ProductId { get; private set; }
    public Guid? CustomerId { get; private set; }
    public string PartRevision { get; private set; } = default!;
    public PpapSubmissionLevel Level { get; private set; }
    public PpapReason Reason { get; private set; }
    public PpapStatus Status { get; private set; }
    public string? Notes { get; private set; }
    public string PreparedBy { get; private set; } = default!;
    public string? SubmittedBy { get; private set; }
    public DateTimeOffset? SubmittedAtUtc { get; private set; }
    public string? DecidedBy { get; private set; }
    public DateTimeOffset? DecidedAtUtc { get; private set; }
    public string? DecisionComment { get; private set; }

    /// <summary>For an interim approval: the last day parts may be shipped under it.</summary>
    public DateOnly? InterimExpiresOn { get; private set; }

    public IReadOnlyList<PpapElement> Elements => _elements;

    public bool IsFinished => Status is PpapStatus.Approved or PpapStatus.Rejected;

    public void RecordElement(
        PpapElementType type,
        PpapElementStatus status,
        string? reference,
        string? comment,
        Guid? fmeaStudyId)
    {
        if (Status is not (PpapStatus.Draft or PpapStatus.Submitted))
        {
            throw new DomainException($"PPAP {Number} is {Status}; its elements can no longer be changed.");
        }
        var element = _elements.First(existing => existing.Type == type);
        if (status is PpapElementStatus.Accepted or PpapElementStatus.Rejected && Status != PpapStatus.Submitted)
        {
            throw new DomainException("The customer's answer on an element can only be recorded after submission.");
        }
        element.Record(status, reference, comment, fmeaStudyId);
    }

    public IReadOnlyList<PpapElementType> MissingRequiredElements()
    {
        return _elements
            .Where(element => element.IsRequired && !element.IsComplete)
            .Select(element => element.Type)
            .ToList();
    }

    public void Submit(DateTimeOffset now, string actor)
    {
        if (Status != PpapStatus.Draft)
        {
            throw new DomainException($"PPAP {Number} is {Status} and cannot be submitted.");
        }
        var missing = MissingRequiredElements();
        if (missing.Count > 0)
        {
            throw new DomainException($"Required elements are still open: {string.Join(", ", missing)}.");
        }
        Status = PpapStatus.Submitted;
        SubmittedBy = Guard.Required(actor, "User", 256);
        SubmittedAtUtc = now;
    }

    /// <summary>Records the customer's decision. The decider must be a different person than the submitter.</summary>
    public void Decide(PpapStatus decision, string? comment, DateOnly? interimExpiresOn, DateTimeOffset now, string actor)
    {
        if (Status != PpapStatus.Submitted)
        {
            throw new DomainException($"PPAP {Number} is {Status}; only a submitted PPAP can be decided.");
        }
        if (decision is not (PpapStatus.Approved or PpapStatus.InterimApproved or PpapStatus.Rejected))
        {
            throw new DomainException("The decision is approved, interim approved or rejected.");
        }
        if (string.Equals(actor, SubmittedBy, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("The person who submitted the PPAP cannot decide it.");
        }
        var cleanedComment = Guard.Optional(comment, "Comment", 1000);
        if (decision == PpapStatus.Rejected && cleanedComment is null)
        {
            throw new DomainException("Say why the submission is rejected.");
        }
        if (decision is PpapStatus.Approved or PpapStatus.InterimApproved)
        {
            var rejected = _elements.Where(element => element.Status == PpapElementStatus.Rejected).ToList();
            if (decision == PpapStatus.Approved && rejected.Count > 0)
            {
                throw new DomainException(
                    $"Elements were rejected by the customer: {string.Join(", ", rejected.Select(element => element.Type))}.");
            }
        }
        if (decision == PpapStatus.InterimApproved)
        {
            if (interimExpiresOn is null || interimExpiresOn <= DateOnly.FromDateTime(now.UtcDateTime))
            {
                throw new DomainException("An interim approval needs an expiry date in the future.");
            }
            InterimExpiresOn = interimExpiresOn;
        }
        Status = decision;
        DecisionComment = cleanedComment;
        DecidedBy = Guard.Required(actor, "User", 256);
        DecidedAtUtc = now;
    }

    /// <summary>True when production parts may be shipped: approved, or interim approved and not yet expired.</summary>
    public bool MayShip(DateOnly today)
    {
        return Status == PpapStatus.Approved
            || (Status == PpapStatus.InterimApproved && InterimExpiresOn is { } expiry && today <= expiry);
    }
}
