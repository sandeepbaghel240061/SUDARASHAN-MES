using MES.Domain.Pharmaceutical;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MES.Shared.Time;

namespace MES.Application.Abstractions;

/// <summary>The password and comment that go with an electronic signature.</summary>
public sealed record SignatureRequest(string? Password, string? Comment);

/// <summary>Settings (section "ESignatures") that make a signature mandatory for certain actions.</summary>
public sealed class ESignatureOptions
{
    public const string Section = "ESignatures";

    /// <summary>Approving a controlled document revision needs the approver's password.</summary>
    public bool RequireForDocumentApproval { get; set; }

    /// <summary>Completing a recipe batch needs the password of the person completing it.</summary>
    public bool RequireForBatchCompletion { get; set; }
}

/// <summary>
/// Makes an electronic signature on any record: the signer proves their identity with their password again, and the
/// signature joins the tamper-evident chain of that record (the same chain the pharmaceutical batch release uses).
/// </summary>
public interface IRecordSigner
{
    /// <summary>
    /// Step 1, called BEFORE the record is changed: checks the password. A wrong password counts as a failed sign-in
    /// and that is saved, so nothing else may be changed in the same unit of work before this succeeds.
    /// Returns true when a signature is to be made, false when none was given and none is required.
    /// </summary>
    Task<bool> VerifyAsync(SignatureRequest? request, bool isRequired, CancellationToken cancellationToken = default);

    /// <summary>Step 2, after <see cref="VerifyAsync"/> returned true: adds the signature to the context (the caller saves).</summary>
    Task<ElectronicSignature> SignAsync(
        string entityType,
        Guid entityId,
        SignatureMeaning meaning,
        string recordContent,
        SignatureRequest request,
        CancellationToken cancellationToken = default);
}

internal sealed class RecordSigner(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IPasswordVerifier passwordVerifier,
    IAccessGuard guard,
    IClock clock) : IRecordSigner
{
    public async Task<bool> VerifyAsync(SignatureRequest? request, bool isRequired, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(request?.Password))
        {
            if (isRequired)
            {
                throw new Common.ValidationFailedException("password", "This action needs an electronic signature: enter your password.");
            }
            return false;
        }
        if (currentUser.UserId is null)
        {
            throw new Common.UnauthenticatedException();
        }
        if (!await passwordVerifier.VerifyCurrentUserAsync(request.Password, cancellationToken))
        {
            throw new Common.ValidationFailedException("password", "The password is not correct. The signature was not made.");
        }
        return true;
    }

    public async Task<ElectronicSignature> SignAsync(
        string entityType,
        Guid entityId,
        SignatureMeaning meaning,
        string recordContent,
        SignatureRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? throw new Common.UnauthenticatedException();
        var previousSignature = (await db.ElectronicSignatures
                .AsNoTracking()
                .Where(signature => signature.EntityType == entityType && signature.EntityId == entityId)
                .OrderByDescending(signature => signature.SignedAtUtc)
                .ThenByDescending(signature => signature.Id)
                .Take(1)
                .ToListAsync(cancellationToken))
            .FirstOrDefault();
        var signature = new ElectronicSignature(
            userId,
            guard.ActorName,
            meaning,
            entityType,
            entityId,
            ElectronicSignature.DigestOf(recordContent),
            request.Comment,
            clock.UtcNow,
            previousSignature?.SignatureHash);
        db.ElectronicSignatures.Add(signature);
        return signature;
    }
}
