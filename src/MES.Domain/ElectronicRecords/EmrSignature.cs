using MES.Domain.Common;
using MES.Domain.Pharmaceutical;

namespace MES.Domain.ElectronicRecords;

/// <summary>
/// A signature that an electronic record needs. It starts as pending (taken over from the signature definition
/// of the record, or requested later by a person) and becomes signed once a user with the required role signs
/// it. A signed signature carries the digest of the record as it was signed and the hash of the signature before
/// it, so a later change to the record or to the signature can be found.
/// </summary>
public class EmrSignature : Entity
{
    private EmrSignature() { }

    internal EmrSignature(
        Guid emrRecordId,
        string stepCode,
        string signatureClass,
        string roleName,
        int sequenceNumber,
        EmrSignatureTimeline timeline,
        bool isBlocking,
        bool isRequested,
        string? reason)
    {
        EmrRecordId = emrRecordId;
        StepCode = Guard.Required(stepCode, "Signature step", 50);
        SignatureClass = Guard.Required(signatureClass, "Signature class", 50);
        RoleName = Guard.Required(roleName, "Role", 100);
        SequenceNumber = sequenceNumber;
        Timeline = timeline;
        IsBlocking = isBlocking;
        IsRequested = isRequested;
        Reason = Guard.Optional(reason, "Reason", 500);
        Status = EmrSignatureStatus.Pending;
    }

    public Guid EmrRecordId { get; private set; }
    public string StepCode { get; private set; } = default!;
    public string SignatureClass { get; private set; } = default!;
    public string RoleName { get; private set; } = default!;
    public int SequenceNumber { get; private set; }
    public EmrSignatureTimeline Timeline { get; private set; }
    public bool IsBlocking { get; private set; }

    /// <summary>The signature was asked for by a person (or after a correction), not by the definition.</summary>
    public bool IsRequested { get; private set; }

    public string? Reason { get; private set; }
    public EmrSignatureStatus Status { get; private set; }

    public Guid? SignerUserId { get; private set; }
    public string? SignerUserName { get; private set; }
    public DateTimeOffset? SignedAtUtc { get; private set; }
    public string? Comment { get; private set; }
    public string? RecordDigest { get; private set; }
    public string? PreviousSignatureHash { get; private set; }
    public string? SignatureHash { get; private set; }

    public string? CancelledBy { get; private set; }
    public DateTimeOffset? CancelledAtUtc { get; private set; }

    /// <summary>True when the signature still has to be given before production may continue.</summary>
    public bool BlocksProduction => Status == EmrSignatureStatus.Pending && Timeline == EmrSignatureTimeline.Inline;

    /// <summary>True when the signature has to be signed before the report may be closed.</summary>
    public bool BlocksClosing => Status == EmrSignatureStatus.Pending && (Timeline == EmrSignatureTimeline.Inline || IsBlocking);

    /// <summary>A pending or cancelled signature has nothing to check; a signed one must still match its hash.</summary>
    public bool IsIntact => Status != EmrSignatureStatus.Signed
        || string.Equals(SignatureHash, ComputeHash(), StringComparison.Ordinal);

    public string? Manifest => Status == EmrSignatureStatus.Signed
        ? $"{SignerUserName} · {SignatureClass} · {SignedAtUtc:u}"
        : null;

    internal void Sign(
        Guid signerUserId,
        string signerUserName,
        string? comment,
        string recordDigest,
        string? previousSignatureHash,
        DateTimeOffset now)
    {
        if (Status != EmrSignatureStatus.Pending)
        {
            throw new DomainException($"The {StepCode} signature is {Status} and cannot be signed.");
        }
        SignerUserId = signerUserId;
        SignerUserName = Guard.Required(signerUserName, "Signer", 256);
        Comment = Guard.Optional(comment, "Comment", 1000);
        RecordDigest = Guard.Required(recordDigest, "Record digest", 100);
        PreviousSignatureHash = previousSignatureHash;
        // Databases keep less precision than a .NET timestamp; the hash must not depend on the lost digits.
        SignedAtUtc = new DateTimeOffset(now.UtcTicks - now.UtcTicks % TimeSpan.TicksPerMillisecond, TimeSpan.Zero);
        Status = EmrSignatureStatus.Signed;
        SignatureHash = ComputeHash();
    }

    internal void Cancel(string actor, DateTimeOffset now)
    {
        if (Status != EmrSignatureStatus.Pending)
        {
            throw new DomainException("Only a signature that has not been signed yet can be cancelled.");
        }
        Status = EmrSignatureStatus.Cancelled;
        CancelledBy = Guard.Required(actor, "User", 256);
        CancelledAtUtc = now;
    }

    private string ComputeHash()
    {
        var content = string.Join(
            "|",
            PreviousSignatureHash ?? "",
            Id.ToString("N"),
            EmrRecordId.ToString("N"),
            StepCode,
            SignatureClass,
            RoleName,
            SignerUserId?.ToString("N") ?? "",
            SignerUserName ?? "",
            RecordDigest ?? "",
            Comment ?? "",
            SignedAtUtc?.UtcDateTime.ToString("O") ?? "");
        return ElectronicSignature.DigestOf(content);
    }
}
