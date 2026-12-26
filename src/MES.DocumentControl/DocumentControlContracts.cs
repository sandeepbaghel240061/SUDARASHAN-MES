using MES.Domain.DocumentControl;

namespace MES.DocumentControl;

public sealed record CreateDocumentRequest(string Code, string Title, DocumentCategory Category, string? OwnerName, bool RequiresAcknowledgement, int? ReviewIntervalMonths, string ContentReference, string ChangeSummary);
public sealed record NewDocumentRevisionRequest(string ContentReference, string ChangeSummary);
public sealed record RejectRevisionRequest(string Reason);
public sealed record ObsoleteDocumentRequest(string Reason);
public sealed record DocumentFilter(DocumentCategory? Category, bool? ReviewOverdue, bool? IncludeObsolete);

public sealed record DocumentRevisionDto(
    Guid Id,
    int Number,
    string ContentReference,
    string ChangeSummary,
    string Author,
    DateTimeOffset CreatedAtUtc,
    DocumentRevisionStatus Status,
    string? ApprovedBy,
    DateTimeOffset? EffectiveFromUtc,
    string? RejectionReason,
    string? ObsoleteReason);

public sealed record DocumentDto(
    Guid Id,
    string Code,
    string Title,
    DocumentCategory Category,
    string OwnerName,
    bool RequiresAcknowledgement,
    int? ReviewIntervalMonths,
    bool IsObsolete,
    int? EffectiveRevisionNumber,
    DateTimeOffset? NextReviewDueUtc,
    bool ReviewOverdue,
    IReadOnlyList<DocumentRevisionDto> Revisions);

public sealed record EffectiveDocumentDto(
    string Code,
    string Title,
    DocumentCategory Category,
    int RevisionNumber,
    string ContentReference,
    DateTimeOffset? EffectiveFromUtc,
    bool RequiresAcknowledgement);

public sealed record DocumentAcknowledgementDto(string UserName, int RevisionNumber, DateTimeOffset AcknowledgedAtUtc);
public sealed record PendingAcknowledgementDto(string DocumentCode, string Title, int RevisionNumber, string ContentReference);
