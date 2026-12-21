using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Pharmaceutical;
using MES.Domain.Production;
using MES.Domain.Quality;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Pharmaceutical;

public interface IBatchReviewService
{
    Task<PagedResult<BatchReviewSummaryDto>> ListAsync(
        PageRequest page,
        BatchReviewFilter filter,
        CancellationToken cancellationToken = default);

    Task<BatchReviewDto> GetAsync(Guid batchReviewId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Opens the review of a completed order (pharma.review): the checklist plus every open nonconformance and
    /// every inspection lot without usage decision as an exception.
    /// </summary>
    Task<BatchReviewDto> OpenAsync(OpenBatchReviewRequest request, CancellationToken cancellationToken = default);

    /// <summary>Looks again for open nonconformances and inspection lots and adds the new ones as exceptions.</summary>
    Task<BatchReviewDto> RefreshAsync(Guid batchReviewId, CancellationToken cancellationToken = default);

    Task<BatchReviewDto> AddItemAsync(Guid batchReviewId, AddReviewItemRequest request, CancellationToken cancellationToken = default);

    Task<BatchReviewDto> RecordItemAsync(
        Guid batchReviewId,
        Guid itemId,
        RecordReviewItemRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>The reviewer states that every item is settled (pharma.review). Looks for new problems first.</summary>
    Task<BatchReviewDto> CompleteReviewAsync(Guid batchReviewId, CancellationToken cancellationToken = default);

    /// <summary>Releases the batch with an electronic signature (pharma.release). The user's password is checked again.</summary>
    Task<BatchReviewDto> ReleaseAsync(Guid batchReviewId, SignedDecisionRequest request, CancellationToken cancellationToken = default);

    Task<BatchReviewDto> RejectAsync(Guid batchReviewId, SignedDecisionRequest request, CancellationToken cancellationToken = default);
}

/// <summary>Batch record review by exception, and the signed release or rejection of the batch.</summary>
internal sealed class BatchReviewService(
    IApplicationDbContext db,
    IAccessGuard guard,
    IAuditTrail audit,
    ICurrentUser currentUser,
    IPasswordVerifier passwordVerifier,
    IClock clock) : IBatchReviewService
{
    private const string NumberPrefix = "BRR";

    public async Task<PagedResult<BatchReviewSummaryDto>> ListAsync(
        PageRequest page,
        BatchReviewFilter filter,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Pharmaceutical.Read, cancellationToken);
        var reviews = db.BatchRecordReviews.AsNoTracking().Include(review => review.Items).AsQueryable();
        if (filter.Status is { } status)
        {
            reviews = reviews.Where(review => review.Status == status);
        }
        if (filter.ProductionOrderId is { } orderId)
        {
            reviews = reviews.Where(review => review.ProductionOrderId == orderId);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            reviews = reviews.Where(review => EF.Functions.Like(review.Number.ToUpper(), pattern, "\\")
                || EF.Functions.Like(review.OrderNumber.ToUpper(), pattern, "\\")
                || (review.BatchNumber != null && EF.Functions.Like(review.BatchNumber.ToUpper(), pattern, "\\")));
        }
        var totalCount = await reviews.CountAsync(cancellationToken);
        var pageOfReviews = await reviews
            .OrderByDescending(review => review.Number)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .ToListAsync(cancellationToken);
        return new PagedResult<BatchReviewSummaryDto>(
            pageOfReviews.Select(Summary).ToList(),
            totalCount,
            page.SafePage,
            page.SafePageSize);
    }

    public async Task<BatchReviewDto> GetAsync(Guid batchReviewId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Pharmaceutical.Read, cancellationToken);
        var review = await db.BatchRecordReviews
            .AsNoTracking()
            .Include(existing => existing.Items)
            .FirstOrDefaultAsync(existing => existing.Id == batchReviewId, cancellationToken)
            ?? throw new NotFoundException("Batch review", batchReviewId);
        return await DetailAsync(review, cancellationToken);
    }

    public async Task<BatchReviewDto> OpenAsync(OpenBatchReviewRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Pharmaceutical.Review, cancellationToken);
        var order = await db.ProductionOrders
            .AsNoTracking()
            .FirstOrDefaultAsync(existing => existing.Id == request.ProductionOrderId, cancellationToken)
            ?? throw new ValidationFailedException("productionOrderId", "Production order not found.");
        if (order.Status is not (OrderStatus.Completed or OrderStatus.Closed))
        {
            throw new ConflictException($"Order {order.Number} is {order.Status}; a batch can be reviewed after production is completed.");
        }
        var alreadyReviewed = await db.BatchRecordReviews.AnyAsync(
            existing => existing.ProductionOrderId == order.Id && existing.Status != BatchReviewStatus.Rejected,
            cancellationToken);
        if (alreadyReviewed)
        {
            throw new ConflictException($"Order {order.Number} already has a batch review.");
        }
        var number = await DocumentNumbering.NextAsync(
            NumberPrefix,
            clock.UtcNow,
            db.BatchRecordReviews.IgnoreQueryFilters().Select(existing => existing.Number),
            db.BatchRecordReviews.Local.Select(existing => existing.Number),
            cancellationToken);
        var review = new BatchRecordReview(number, order.Id, order.Number, order.BatchNumber, guard.ActorName);
        await AddFoundExceptionsAsync(review, cancellationToken);
        db.BatchRecordReviews.Add(review);
        audit.Record(
            AuditAction.Created,
            nameof(BatchRecordReview),
            review.Id.ToString(),
            $"Opened batch review {review.Number} for order {order.Number}");
        await db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(review, cancellationToken);
    }

    public async Task<BatchReviewDto> RefreshAsync(Guid batchReviewId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Pharmaceutical.Review, cancellationToken);
        var review = await LoadAsync(batchReviewId, cancellationToken);
        await AddFoundExceptionsAsync(review, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(review, cancellationToken);
    }

    public async Task<BatchReviewDto> AddItemAsync(
        Guid batchReviewId,
        AddReviewItemRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Pharmaceutical.Review, cancellationToken);
        var review = await LoadAsync(batchReviewId, cancellationToken);
        review.AddManualItem(request.Description);
        await db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(review, cancellationToken);
    }

    public async Task<BatchReviewDto> RecordItemAsync(
        Guid batchReviewId,
        Guid itemId,
        RecordReviewItemRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Pharmaceutical.Review, cancellationToken);
        var review = await LoadAsync(batchReviewId, cancellationToken);
        review.RecordItem(itemId, request.Result, request.Comment, clock.UtcNow, guard.ActorName);
        await db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(review, cancellationToken);
    }

    public async Task<BatchReviewDto> CompleteReviewAsync(Guid batchReviewId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Pharmaceutical.Review, cancellationToken);
        var review = await LoadAsync(batchReviewId, cancellationToken);
        // Something may have been reported since the review was opened; a new problem must be settled first.
        await AddFoundExceptionsAsync(review, cancellationToken);
        review.CompleteReview(clock.UtcNow, guard.ActorName);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(BatchRecordReview),
            review.Id.ToString(),
            $"Batch review {review.Number} completed, ready for release decision");
        await db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(review, cancellationToken);
    }

    public Task<BatchReviewDto> ReleaseAsync(
        Guid batchReviewId,
        SignedDecisionRequest request,
        CancellationToken cancellationToken = default)
    {
        return DecideAsync(batchReviewId, request, SignatureMeaning.Released, cancellationToken);
    }

    public Task<BatchReviewDto> RejectAsync(
        Guid batchReviewId,
        SignedDecisionRequest request,
        CancellationToken cancellationToken = default)
    {
        return DecideAsync(batchReviewId, request, SignatureMeaning.Rejected, cancellationToken);
    }

    private async Task<BatchReviewDto> DecideAsync(
        Guid batchReviewId,
        SignedDecisionRequest request,
        SignatureMeaning meaning,
        CancellationToken cancellationToken)
    {
        await guard.DemandAsync(Permissions.Pharmaceutical.Release, cancellationToken);
        var review = await LoadAsync(batchReviewId, cancellationToken);

        // A problem reported after the review was completed blocks the release.
        if (await AddFoundExceptionsAsync(review, cancellationToken))
        {
            await db.SaveChangesAsync(cancellationToken);
            throw new ConflictException(
                "New problems were found since the review was completed. The review is open again; settle them first.");
        }
        if (currentUser.UserId is not { } userId)
        {
            throw new UnauthenticatedException();
        }
        if (!await passwordVerifier.VerifyCurrentUserAsync(request.Password, cancellationToken))
        {
            throw new ValidationFailedException("password", "The password is not correct. The signature was not made.");
        }

        var previousSignature = (await db.ElectronicSignatures
                .AsNoTracking()
                .Where(signature => signature.EntityType == nameof(BatchRecordReview) && signature.EntityId == review.Id)
                .OrderByDescending(signature => signature.SignedAtUtc)
                .ThenByDescending(signature => signature.Id)
                .Take(1)
                .ToListAsync(cancellationToken))
            .FirstOrDefault();
        var now = clock.UtcNow;
        var signature = new ElectronicSignature(
            userId,
            guard.ActorName,
            meaning,
            nameof(BatchRecordReview),
            review.Id,
            ElectronicSignature.DigestOf(review.SignedContent()),
            request.Comment,
            now,
            previousSignature?.SignatureHash);

        // The review checks its own rules (status, a different person than the reviewer) before anything is saved.
        if (meaning == SignatureMeaning.Released)
        {
            review.Release(signature.Id, request.Comment, now, guard.ActorName);
        }
        else
        {
            review.Reject(signature.Id, request.Comment ?? "", now, guard.ActorName);
        }
        db.ElectronicSignatures.Add(signature);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(BatchRecordReview),
            review.Id.ToString(),
            $"Batch {review.BatchNumber ?? review.OrderNumber} {meaning} with electronic signature ({signature.Manifest})");
        await db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(review, cancellationToken);
    }

    private async Task<BatchRecordReview> LoadAsync(Guid batchReviewId, CancellationToken cancellationToken)
    {
        return await db.BatchRecordReviews
            .Include(existing => existing.Items)
            .FirstOrDefaultAsync(existing => existing.Id == batchReviewId, cancellationToken)
            ?? throw new NotFoundException("Batch review", batchReviewId);
    }

    /// <summary>Adds open nonconformances and undecided inspection lots of the order. True when something new was added.</summary>
    private async Task<bool> AddFoundExceptionsAsync(BatchRecordReview review, CancellationToken cancellationToken)
    {
        var anythingAdded = false;
        var openNonconformances = await db.Nonconformances
            .AsNoTracking()
            .Where(nonconformance => nonconformance.ProductionOrderId == review.ProductionOrderId
                && nonconformance.Status != NonconformanceStatus.Closed
                && nonconformance.Status != NonconformanceStatus.Cancelled)
            .ToListAsync(cancellationToken);
        foreach (var nonconformance in openNonconformances)
        {
            var description = $"Open nonconformance {nonconformance.Number}: {nonconformance.Title}";
            anythingAdded |= review.Status is BatchReviewStatus.Open or BatchReviewStatus.ReadyForRelease
                && review.AddException(description, nameof(Nonconformance), nonconformance.Id);
        }
        var undecidedLots = await db.InspectionLots
            .AsNoTracking()
            .Where(lot => lot.ProductionOrderId == review.ProductionOrderId
                && lot.Status != InspectionLotStatus.Decided
                && lot.Status != InspectionLotStatus.Cancelled)
            .ToListAsync(cancellationToken);
        foreach (var lot in undecidedLots)
        {
            var description = $"Inspection lot {lot.Number} has no usage decision ({lot.Status})";
            anythingAdded |= review.Status is BatchReviewStatus.Open or BatchReviewStatus.ReadyForRelease
                && review.AddException(description, nameof(InspectionLot), lot.Id);
        }
        return anythingAdded;
    }

    private static BatchReviewSummaryDto Summary(BatchRecordReview review)
    {
        return new BatchReviewSummaryDto(
            review.Id,
            review.Number,
            review.ProductionOrderId,
            review.OrderNumber,
            review.BatchNumber,
            review.Status,
            review.Items.Count,
            review.Items.Count(item => !item.IsSettled),
            review.OpenedBy,
            review.ReviewedBy,
            review.DecidedBy,
            review.DecidedAtUtc);
    }

    private async Task<BatchReviewDto> DetailAsync(BatchRecordReview review, CancellationToken cancellationToken)
    {
        ElectronicSignatureDto? decisionSignature = null;
        if (review.DecisionSignatureId is { } signatureId)
        {
            var signature = await db.ElectronicSignatures
                .AsNoTracking()
                .FirstOrDefaultAsync(existing => existing.Id == signatureId, cancellationToken);
            decisionSignature = signature is null ? null : SignatureService.ToDto(signature);
        }
        var items = review.Items
            .OrderBy(item => item.Kind)
            .ThenBy(item => item.Description, StringComparer.Ordinal)
            .Select(item => new BatchReviewItemDto(
                item.Id,
                item.Kind,
                item.Description,
                item.ReferenceType,
                item.ReferenceId,
                item.Result,
                item.Comment,
                item.ReviewedBy,
                item.ReviewedAtUtc))
            .ToList();
        return new BatchReviewDto(Summary(review), review.DecisionComment, items, decisionSignature, review.Version);
    }
}
