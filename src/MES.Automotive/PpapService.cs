using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Automotive;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Automotive;

public interface IPpapService
{
    Task<PagedResult<PpapSummaryDto>> ListAsync(PageRequest page, PpapFilter filter, CancellationToken cancellationToken = default);
    Task<PpapSubmissionDto> GetAsync(Guid ppapSubmissionId, CancellationToken cancellationToken = default);

    /// <summary>Starts a submission (automotive.manage). The 18 elements are created from the submission level.</summary>
    Task<PpapSubmissionDto> CreateAsync(PpapSubmissionRequest request, CancellationToken cancellationToken = default);

    Task<PpapSubmissionDto> RecordElementAsync(
        Guid ppapSubmissionId,
        PpapElementType elementType,
        PpapElementRequest request,
        CancellationToken cancellationToken = default);

    Task<PpapSubmissionDto> SubmitAsync(Guid ppapSubmissionId, CancellationToken cancellationToken = default);

    /// <summary>Records the customer's decision (automotive.approve). The submitter cannot decide.</summary>
    Task<PpapSubmissionDto> DecideAsync(Guid ppapSubmissionId, PpapDecisionRequest request, CancellationToken cancellationToken = default);

    /// <summary>Whether production parts of the product may be shipped: an approved (or unexpired interim) PPAP exists.</summary>
    Task<bool> MayShipAsync(Guid productId, CancellationToken cancellationToken = default);
}

/// <summary>PPAP submissions: element checklist by level, submission and the customer decision.</summary>
internal sealed class PpapService(IApplicationDbContext db, IAccessGuard guard, IAuditTrail audit, IClock clock) : IPpapService
{
    private const string NumberPrefix = "PPAP";

    private DateOnly Today => DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);

    public async Task<PagedResult<PpapSummaryDto>> ListAsync(
        PageRequest page,
        PpapFilter filter,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Automotive.Read, cancellationToken);
        var submissions = db.PpapSubmissions.AsNoTracking().Include(submission => submission.Elements).AsQueryable();
        if (filter.Status is { } status)
        {
            submissions = submissions.Where(submission => submission.Status == status);
        }
        if (filter.ProductId is { } productId)
        {
            submissions = submissions.Where(submission => submission.ProductId == productId);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            submissions = submissions.Where(submission => EF.Functions.Like(submission.Number.ToUpper(), pattern, "\\"));
        }
        var totalCount = await submissions.CountAsync(cancellationToken);
        var pageOfSubmissions = await submissions
            .OrderByDescending(submission => submission.Number)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .ToListAsync(cancellationToken);
        var summaries = new List<PpapSummaryDto>();
        foreach (var submission in pageOfSubmissions)
        {
            summaries.Add(await SummaryAsync(submission, cancellationToken));
        }
        return new PagedResult<PpapSummaryDto>(summaries, totalCount, page.SafePage, page.SafePageSize);
    }

    public async Task<PpapSubmissionDto> GetAsync(Guid ppapSubmissionId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Automotive.Read, cancellationToken);
        var submission = await db.PpapSubmissions
            .AsNoTracking()
            .Include(existing => existing.Elements)
            .FirstOrDefaultAsync(existing => existing.Id == ppapSubmissionId, cancellationToken)
            ?? throw new NotFoundException("PPAP submission", ppapSubmissionId);
        return await DetailAsync(submission, cancellationToken);
    }

    public async Task<PpapSubmissionDto> CreateAsync(PpapSubmissionRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Automotive.Manage, cancellationToken);
        if (!await db.Products.AnyAsync(product => product.Id == request.ProductId, cancellationToken))
        {
            throw new ValidationFailedException("productId", "Product not found.");
        }
        var number = await DocumentNumbering.NextAsync(
            NumberPrefix,
            clock.UtcNow,
            db.PpapSubmissions.IgnoreQueryFilters().Select(existing => existing.Number),
            db.PpapSubmissions.Local.Select(existing => existing.Number),
            cancellationToken);
        var submission = new PpapSubmission(
            number,
            request.ProductId,
            request.CustomerId,
            request.PartRevision,
            request.Level,
            request.Reason,
            request.Notes,
            guard.ActorName);
        db.PpapSubmissions.Add(submission);
        audit.Record(
            AuditAction.Created,
            nameof(PpapSubmission),
            submission.Id.ToString(),
            $"Started PPAP {submission.Number} at level {(int)submission.Level}");
        await db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(submission, cancellationToken);
    }

    public async Task<PpapSubmissionDto> RecordElementAsync(
        Guid ppapSubmissionId,
        PpapElementType elementType,
        PpapElementRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Automotive.Manage, cancellationToken);
        var submission = await LoadAsync(ppapSubmissionId, cancellationToken);
        if (request.FmeaStudyId is { } fmeaStudyId)
        {
            await EnsureReleasedFmeaAsync(fmeaStudyId, elementType, submission.ProductId, cancellationToken);
        }
        submission.RecordElement(elementType, request.Status, request.Reference, request.Comment, request.FmeaStudyId);
        audit.Record(
            AuditAction.Updated,
            nameof(PpapSubmission),
            submission.Id.ToString(),
            $"PPAP {submission.Number}: {elementType} set to {request.Status}");
        await db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(submission, cancellationToken);
    }

    public async Task<PpapSubmissionDto> SubmitAsync(Guid ppapSubmissionId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Automotive.Manage, cancellationToken);
        var submission = await LoadAsync(ppapSubmissionId, cancellationToken);
        submission.Submit(clock.UtcNow, guard.ActorName);
        audit.Record(AuditAction.BusinessEvent, nameof(PpapSubmission), submission.Id.ToString(), $"Submitted PPAP {submission.Number}");
        await db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(submission, cancellationToken);
    }

    public async Task<PpapSubmissionDto> DecideAsync(
        Guid ppapSubmissionId,
        PpapDecisionRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Automotive.Approve, cancellationToken);
        var submission = await LoadAsync(ppapSubmissionId, cancellationToken);
        submission.Decide(request.Decision, request.Comment, request.InterimExpiresOn, clock.UtcNow, guard.ActorName);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(PpapSubmission),
            submission.Id.ToString(),
            $"PPAP {submission.Number}: {request.Decision}");
        await db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(submission, cancellationToken);
    }

    public async Task<bool> MayShipAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Automotive.Read, cancellationToken);
        var candidates = await db.PpapSubmissions
            .AsNoTracking()
            .Where(submission => submission.ProductId == productId
                && (submission.Status == PpapStatus.Approved || submission.Status == PpapStatus.InterimApproved))
            .ToListAsync(cancellationToken);
        return candidates.Any(submission => submission.MayShip(Today));
    }

    private async Task<PpapSubmission> LoadAsync(Guid ppapSubmissionId, CancellationToken cancellationToken)
    {
        return await db.PpapSubmissions
            .Include(existing => existing.Elements)
            .FirstOrDefaultAsync(existing => existing.Id == ppapSubmissionId, cancellationToken)
            ?? throw new NotFoundException("PPAP submission", ppapSubmissionId);
    }

    private async Task EnsureReleasedFmeaAsync(
        Guid fmeaStudyId,
        PpapElementType elementType,
        Guid productId,
        CancellationToken cancellationToken)
    {
        var study = await db.FmeaStudies
            .AsNoTracking()
            .FirstOrDefaultAsync(existing => existing.Id == fmeaStudyId, cancellationToken)
            ?? throw new ValidationFailedException("fmeaStudyId", "FMEA not found.");
        var expectedType = elementType == PpapElementType.DesignFmea ? FmeaType.Design : FmeaType.Process;
        if (study.Type != expectedType)
        {
            throw new ValidationFailedException("fmeaStudyId", $"This element needs a {expectedType} FMEA.");
        }
        if (study.Status != FmeaStatus.Released)
        {
            throw new ValidationFailedException("fmeaStudyId", $"FMEA {study.Code} is {study.Status}; release it first.");
        }
        if (study.ProductId is { } studyProductId && studyProductId != productId)
        {
            throw new ValidationFailedException("fmeaStudyId", $"FMEA {study.Code} belongs to another product.");
        }
    }

    private async Task<PpapSummaryDto> SummaryAsync(PpapSubmission submission, CancellationToken cancellationToken)
    {
        var productCode = await db.Products
            .AsNoTracking()
            .Where(product => product.Id == submission.ProductId)
            .Select(product => product.Code)
            .FirstOrDefaultAsync(cancellationToken);
        return new PpapSummaryDto(
            submission.Id,
            submission.Number,
            submission.ProductId,
            productCode,
            submission.CustomerId,
            submission.PartRevision,
            submission.Level,
            submission.Reason,
            submission.Status,
            submission.MissingRequiredElements().Count,
            submission.SubmittedBy,
            submission.SubmittedAtUtc,
            submission.DecidedBy,
            submission.DecidedAtUtc,
            submission.InterimExpiresOn,
            submission.MayShip(Today));
    }

    private async Task<PpapSubmissionDto> DetailAsync(PpapSubmission submission, CancellationToken cancellationToken)
    {
        var elements = submission.Elements
            .OrderBy(element => (int)element.Type)
            .Select(element => new PpapElementDto(
                element.Type,
                element.IsRequired,
                element.Status,
                element.Reference,
                element.Comment,
                element.FmeaStudyId))
            .ToList();
        return new PpapSubmissionDto(
            await SummaryAsync(submission, cancellationToken),
            submission.Notes,
            submission.PreparedBy,
            submission.DecisionComment,
            elements,
            submission.Version);
    }
}
