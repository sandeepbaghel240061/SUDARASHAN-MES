using MES.Domain.Pharmaceutical;
using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Common;
using MES.Domain.DocumentControl;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.DocumentControl;

public interface IDocumentControlService
{
    Task<DocumentDto> CreateAsync(CreateDocumentRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<DocumentDto>> ListAsync(PageRequest page, DocumentFilter filter, CancellationToken cancellationToken = default);
    Task<DocumentDto> GetAsync(Guid documentId, CancellationToken cancellationToken = default);

    /// <summary>The effective revision of a document by its code (the SOP shown at the terminal). Null when there is none.</summary>
    Task<EffectiveDocumentDto?> GetEffectiveByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task<DocumentDto> NewRevisionAsync(Guid documentId, NewDocumentRevisionRequest request, CancellationToken cancellationToken = default);
    Task<DocumentDto> SubmitAsync(Guid documentId, int revisionNumber, CancellationToken cancellationToken = default);
    Task<DocumentDto> ApproveAsync(Guid documentId, int revisionNumber, SignatureRequest? signature = null, CancellationToken cancellationToken = default);
    Task<DocumentDto> RejectAsync(Guid documentId, int revisionNumber, RejectRevisionRequest request, CancellationToken cancellationToken = default);
    Task<DocumentDto> MakeObsoleteAsync(Guid documentId, ObsoleteDocumentRequest request, CancellationToken cancellationToken = default);
    Task<DocumentAcknowledgementDto> AcknowledgeAsync(Guid documentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DocumentAcknowledgementDto>> ListAcknowledgementsAsync(Guid documentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PendingAcknowledgementDto>> PendingForMeAsync(CancellationToken cancellationToken = default);
}

internal sealed class DocumentControlService(
    IApplicationDbContext db,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock,
    IRecordSigner recordSigner,
    Microsoft.Extensions.Options.IOptions<ESignatureOptions> signatureOptions) : IDocumentControlService
{
    public async Task<DocumentDto> CreateAsync(CreateDocumentRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Documents.Author, cancellationToken);
        var document = new ControlledDocument(
            request.Code, request.Title, request.Category, string.IsNullOrWhiteSpace(request.OwnerName) ? guard.ActorName : request.OwnerName,
            request.RequiresAcknowledgement, request.ReviewIntervalMonths);
        if (await db.ControlledDocuments.AnyAsync(existing => existing.Code == document.Code, cancellationToken))
        {
            throw new ConflictException($"Document {document.Code} already exists.");
        }
        var revision = document.AddRevision(request.ContentReference, request.ChangeSummary, guard.ActorName, clock.UtcNow);
        db.ControlledDocuments.Add(document);
        db.DocumentRevisions.Add(revision);
        audit.Record(AuditAction.BusinessEvent, nameof(ControlledDocument), document.Id.ToString(), $"Document {document.Code} created with revision 1 as draft");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(document, clock.UtcNow);
    }

    public async Task<PagedResult<DocumentDto>> ListAsync(PageRequest page, DocumentFilter filter, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Documents.Read, cancellationToken);
        var now = clock.UtcNow;
        var documents = db.ControlledDocuments.AsNoTracking().Include(document => document.Revisions).AsQueryable();
        if (filter.IncludeObsolete != true)
        {
            documents = documents.Where(document => !document.IsObsolete);
        }
        if (filter.Category is { } category)
        {
            documents = documents.Where(document => document.Category == category);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            documents = documents.Where(document => EF.Functions.Like(document.Code.ToUpper(), pattern, "\\") || EF.Functions.Like(document.Title.ToUpper(), pattern, "\\"));
        }
        var all = await documents.OrderBy(document => document.Code).ToListAsync(cancellationToken);
        if (filter.ReviewOverdue == true)
        {
            all = all.Where(document => document.NextReviewDueUtc is { } due && due < now).ToList();
        }
        var pageOfDocuments = all.Skip(page.Skip).Take(page.SafePageSize).Select(document => ToDto(document, now)).ToList();
        return new PagedResult<DocumentDto>(pageOfDocuments, all.Count, page.SafePage, page.SafePageSize);
    }

    public async Task<DocumentDto> GetAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Documents.Read, cancellationToken);
        return ToDto(await LoadAsync(documentId, cancellationToken), clock.UtcNow);
    }

    public async Task<EffectiveDocumentDto?> GetEffectiveByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Documents.Read, cancellationToken);
        var normalizedCode = (code ?? string.Empty).Trim().ToUpperInvariant();
        var document = await db.ControlledDocuments
            .Include(controlledDocument => controlledDocument.Revisions)
            .FirstOrDefaultAsync(controlledDocument => controlledDocument.Code == normalizedCode && !controlledDocument.IsObsolete, cancellationToken);
        var revision = document?.EffectiveRevision;
        if (document is null || revision is null)
        {
            return null;
        }
        return new EffectiveDocumentDto(
            document.Code, document.Title, document.Category, revision.Number, revision.ContentReference,
            revision.EffectiveFromUtc, document.RequiresAcknowledgement);
    }

    public async Task<DocumentDto> NewRevisionAsync(Guid documentId, NewDocumentRevisionRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Documents.Author, cancellationToken);
        var document = await LoadAsync(documentId, cancellationToken);
        var revision = document.AddRevision(request.ContentReference, request.ChangeSummary, guard.ActorName, clock.UtcNow);
        db.DocumentRevisions.Add(revision);
        audit.Record(AuditAction.BusinessEvent, nameof(ControlledDocument), document.Id.ToString(), $"Document {document.Code}: revision {revision.Number} started");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(document, clock.UtcNow);
    }

    public async Task<DocumentDto> SubmitAsync(Guid documentId, int revisionNumber, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Documents.Author, cancellationToken);
        var document = await LoadAsync(documentId, cancellationToken);
        document.Submit(revisionNumber);
        audit.Record(AuditAction.BusinessEvent, nameof(ControlledDocument), document.Id.ToString(), $"Document {document.Code}: revision {revisionNumber} sent to review");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(document, clock.UtcNow);
    }

    public async Task<DocumentDto> ApproveAsync(Guid documentId, int revisionNumber, SignatureRequest? signature = null, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Documents.Approve, cancellationToken);
        var document = await LoadAsync(documentId, cancellationToken);
        // The password is checked first: a wrong password is saved as a failed attempt and must not carry a half-done approval with it.
        var isSigned = await recordSigner.VerifyAsync(signature, signatureOptions.Value.RequireForDocumentApproval, cancellationToken);
        var approvedRevision = document.Approve(revisionNumber, guard.ActorName, clock.UtcNow);
        // The signature is made over what is being approved: the document, the revision and its content reference.
        var electronicSignature = isSigned
            ? await recordSigner.SignAsync(
                nameof(DocumentRevision),
                approvedRevision.Id,
                SignatureMeaning.Approved,
                $"{document.Code}|{revisionNumber}|{approvedRevision.ContentReference}|{approvedRevision.ChangeSummary}|{approvedRevision.Author}",
                signature!,
                cancellationToken)
            : null;
        audit.Record(AuditAction.BusinessEvent, nameof(ControlledDocument), document.Id.ToString(), $"Document {document.Code}: revision {revisionNumber} approved and effective" + (electronicSignature is null ? string.Empty : $" with electronic signature ({electronicSignature.Manifest})"));
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(document, clock.UtcNow);
    }

    public async Task<DocumentDto> RejectAsync(Guid documentId, int revisionNumber, RejectRevisionRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Documents.Approve, cancellationToken);
        var document = await LoadAsync(documentId, cancellationToken);
        document.Reject(revisionNumber, request.Reason, guard.ActorName);
        audit.Record(AuditAction.BusinessEvent, nameof(ControlledDocument), document.Id.ToString(), $"Document {document.Code}: revision {revisionNumber} sent back to draft");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(document, clock.UtcNow);
    }

    public async Task<DocumentDto> MakeObsoleteAsync(Guid documentId, ObsoleteDocumentRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Documents.Approve, cancellationToken);
        var document = await LoadAsync(documentId, cancellationToken);
        document.MakeObsolete(request.Reason, clock.UtcNow);
        audit.Record(AuditAction.BusinessEvent, nameof(ControlledDocument), document.Id.ToString(), $"Document {document.Code} made obsolete: {request.Reason}");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(document, clock.UtcNow);
    }

    public async Task<DocumentAcknowledgementDto> AcknowledgeAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Documents.Read, cancellationToken);
        var document = await LoadAsync(documentId, cancellationToken);
        var effective = document.EffectiveRevision
            ?? throw new DomainException($"Document {document.Code} has no effective revision to acknowledge.");
        var userName = guard.ActorName;
        if (await db.DocumentAcknowledgements.AnyAsync(existing => existing.RevisionId == effective.Id && existing.UserName == userName, cancellationToken))
        {
            throw new ConflictException($"You already acknowledged revision {effective.Number} of {document.Code}.");
        }
        var acknowledgement = new DocumentAcknowledgement(document.Id, effective.Id, effective.Number, userName, clock.UtcNow);
        db.DocumentAcknowledgements.Add(acknowledgement);
        await db.SaveChangesAsync(cancellationToken);
        return new DocumentAcknowledgementDto(acknowledgement.UserName, acknowledgement.RevisionNumber, acknowledgement.AcknowledgedAtUtc);
    }

    public async Task<IReadOnlyList<DocumentAcknowledgementDto>> ListAcknowledgementsAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Documents.Approve, cancellationToken);
        var acknowledgements = await db.DocumentAcknowledgements.AsNoTracking()
            .Where(acknowledgement => acknowledgement.DocumentId == documentId)
            .OrderByDescending(acknowledgement => acknowledgement.AcknowledgedAtUtc)
            .ToListAsync(cancellationToken);
        return acknowledgements.Select(acknowledgement => new DocumentAcknowledgementDto(acknowledgement.UserName, acknowledgement.RevisionNumber, acknowledgement.AcknowledgedAtUtc)).ToList();
    }

    public async Task<IReadOnlyList<PendingAcknowledgementDto>> PendingForMeAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Documents.Read, cancellationToken);
        var userName = guard.ActorName;
        var required = await db.ControlledDocuments.AsNoTracking().Include(document => document.Revisions)
            .Where(document => document.RequiresAcknowledgement && !document.IsObsolete)
            .ToListAsync(cancellationToken);
        var acknowledgedRevisionIds = await db.DocumentAcknowledgements.AsNoTracking()
            .Where(acknowledgement => acknowledgement.UserName == userName)
            .Select(acknowledgement => acknowledgement.RevisionId)
            .ToListAsync(cancellationToken);
        return required
            .Where(document => document.EffectiveRevision is { } effective && !acknowledgedRevisionIds.Contains(effective.Id))
            .OrderBy(document => document.Code)
            .Select(document => new PendingAcknowledgementDto(document.Code, document.Title, document.EffectiveRevision!.Number, document.EffectiveRevision.ContentReference))
            .ToList();
    }

    private async Task<ControlledDocument> LoadAsync(Guid documentId, CancellationToken cancellationToken)
        => await db.ControlledDocuments.Include(document => document.Revisions).FirstOrDefaultAsync(existing => existing.Id == documentId, cancellationToken)
            ?? throw new NotFoundException("ControlledDocument", documentId);

    private static DocumentDto ToDto(ControlledDocument document, DateTimeOffset now)
    {
        var nextReviewDue = document.NextReviewDueUtc;
        return new DocumentDto(
            document.Id, document.Code, document.Title, document.Category, document.OwnerName, document.RequiresAcknowledgement,
            document.ReviewIntervalMonths, document.IsObsolete, document.EffectiveRevision?.Number, nextReviewDue,
            nextReviewDue is { } due && due < now,
            document.Revisions.OrderBy(revision => revision.Number).Select(revision => new DocumentRevisionDto(
                revision.Id, revision.Number, revision.ContentReference, revision.ChangeSummary, revision.Author, revision.CreatedAtUtc,
                revision.Status, revision.ApprovedBy, revision.EffectiveFromUtc, revision.RejectionReason, revision.ObsoleteReason)).ToList());
    }
}
