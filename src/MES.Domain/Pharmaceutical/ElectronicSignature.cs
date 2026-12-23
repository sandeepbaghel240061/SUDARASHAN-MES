using System.Security.Cryptography;
using System.Text;
using MES.Domain.Common;

namespace MES.Domain.Pharmaceutical;

/// <summary>
/// An electronic signature on a record. It is created only after the signer has proved their identity again (the
/// service checks the password) and it can never be changed. Each signature carries the digest of the record as
/// it was signed and the hash of the previous signature on the same record, so changing or removing a signature
/// later breaks the chain and <see cref="IsIntact"/> reports it.
/// </summary>
public class ElectronicSignature : TenantEntity
{
    private ElectronicSignature() { }

    public ElectronicSignature(
        Guid signerUserId,
        string signerUserName,
        SignatureMeaning meaning,
        string entityType,
        Guid entityId,
        string recordDigest,
        string? comment,
        DateTimeOffset signedAtUtc,
        string? previousSignatureHash)
    {
        SignerUserId = signerUserId;
        SignerUserName = Guard.Required(signerUserName, "Signer", 256);
        Meaning = meaning;
        EntityType = Guard.Required(entityType, "Record type", 100);
        EntityId = entityId;
        RecordDigest = Guard.Required(recordDigest, "Record digest", 100);
        Comment = Guard.Optional(comment, "Comment", 1000);
        // Databases keep less precision than a .NET timestamp; the hash must not depend on the lost digits.
        SignedAtUtc = new DateTimeOffset(signedAtUtc.UtcTicks - signedAtUtc.UtcTicks % TimeSpan.TicksPerMillisecond, TimeSpan.Zero);
        PreviousSignatureHash = previousSignatureHash;
        SignatureHash = ComputeHash();
    }

    public Guid SignerUserId { get; private set; }
    public string SignerUserName { get; private set; } = default!;
    public SignatureMeaning Meaning { get; private set; }
    public string EntityType { get; private set; } = default!;
    public Guid EntityId { get; private set; }

    /// <summary>SHA-256 of the content of the record at the time of signing.</summary>
    public string RecordDigest { get; private set; } = default!;
    public string? Comment { get; private set; }
    public DateTimeOffset SignedAtUtc { get; private set; }
    public string? PreviousSignatureHash { get; private set; }
    public string SignatureHash { get; private set; } = default!;

    /// <summary>The text shown next to the signature on reports: who signed, what it means and when.</summary>
    public string Manifest => $"{SignerUserName} · {Meaning} · {SignedAtUtc:u}";

    public bool IsIntact => string.Equals(SignatureHash, ComputeHash(), StringComparison.Ordinal);

    public static string DigestOf(string recordContent)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(recordContent)));
    }

    private string ComputeHash()
    {
        var content = string.Join(
            "|",
            PreviousSignatureHash ?? "",
            Id.ToString("N"),
            SignerUserId.ToString("N"),
            SignerUserName,
            Meaning,
            EntityType,
            EntityId.ToString("N"),
            RecordDigest,
            Comment ?? "",
            SignedAtUtc.UtcDateTime.ToString("O"));
        return DigestOf(content);
    }
}
