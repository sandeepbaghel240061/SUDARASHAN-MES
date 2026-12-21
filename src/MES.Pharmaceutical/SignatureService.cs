using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Pharmaceutical;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Pharmaceutical;

public interface ISignatureService
{
    /// <summary>The signatures on a record and whether they are intact (pharma.read).</summary>
    Task<IReadOnlyList<ElectronicSignatureDto>> ForRecordAsync(
        string entityType,
        Guid entityId,
        CancellationToken cancellationToken = default);

    /// <summary>Checks the chain of signatures of a batch review against its current content.</summary>
    Task<SignatureVerificationDto> VerifyBatchReviewAsync(Guid batchReviewId, CancellationToken cancellationToken = default);
}

internal sealed class SignatureService(IApplicationDbContext db, IAccessGuard guard) : ISignatureService
{
    public async Task<IReadOnlyList<ElectronicSignatureDto>> ForRecordAsync(
        string entityType,
        Guid entityId,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Pharmaceutical.Read, cancellationToken);
        var signatures = await LoadAsync(entityType, entityId, cancellationToken);
        return signatures.Select(ToDto).ToList();
    }

    public async Task<SignatureVerificationDto> VerifyBatchReviewAsync(Guid batchReviewId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Pharmaceutical.Read, cancellationToken);
        var review = await db.BatchRecordReviews
            .AsNoTracking()
            .Include(existing => existing.Items)
            .FirstOrDefaultAsync(existing => existing.Id == batchReviewId, cancellationToken)
            ?? throw new NotFoundException("Batch review", batchReviewId);
        var signatures = await LoadAsync(nameof(BatchRecordReview), batchReviewId, cancellationToken);

        var chainIntact = true;
        string? previousHash = null;
        foreach (var signature in signatures)
        {
            if (!signature.IsIntact || signature.PreviousSignatureHash != previousHash)
            {
                chainIntact = false;
            }
            previousHash = signature.SignatureHash;
        }
        var recordUnchanged = signatures.Count > 0
            && signatures[^1].RecordDigest == ElectronicSignature.DigestOf(review.SignedContent());
        return new SignatureVerificationDto(
            nameof(BatchRecordReview),
            batchReviewId,
            signatures.Count,
            chainIntact,
            recordUnchanged,
            signatures.Select(ToDto).ToList());
    }

    internal async Task<List<ElectronicSignature>> LoadAsync(string entityType, Guid entityId, CancellationToken cancellationToken)
    {
        return await db.ElectronicSignatures
            .AsNoTracking()
            .Where(signature => signature.EntityType == entityType && signature.EntityId == entityId)
            .OrderBy(signature => signature.SignedAtUtc)
            .ThenBy(signature => signature.Id)
            .ToListAsync(cancellationToken);
    }

    internal static ElectronicSignatureDto ToDto(ElectronicSignature signature)
    {
        return new ElectronicSignatureDto(
            signature.Id,
            signature.SignerUserName,
            signature.Meaning,
            signature.EntityType,
            signature.EntityId,
            signature.Comment,
            signature.SignedAtUtc,
            signature.Manifest,
            signature.IsIntact);
    }
}
