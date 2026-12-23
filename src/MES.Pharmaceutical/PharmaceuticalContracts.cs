using MES.Domain.Pharmaceutical;

namespace MES.Pharmaceutical;

public sealed record OpenBatchReviewRequest(Guid ProductionOrderId);

public sealed record RecordReviewItemRequest(BatchReviewItemResult Result, string? Comment);

public sealed record AddReviewItemRequest(string Description);

/// <summary>The decision on a batch, signed with the user's password.</summary>
public sealed record SignedDecisionRequest(string Password, string? Comment);

public sealed record BatchReviewFilter(BatchReviewStatus? Status = null, Guid? ProductionOrderId = null);

public sealed record BatchReviewSummaryDto(
    Guid Id,
    string Number,
    Guid ProductionOrderId,
    string OrderNumber,
    string? BatchNumber,
    BatchReviewStatus Status,
    int ItemCount,
    int OpenItemCount,
    string OpenedBy,
    string? ReviewedBy,
    string? DecidedBy,
    DateTimeOffset? DecidedAtUtc);

public sealed record BatchReviewItemDto(
    Guid Id,
    BatchReviewItemKind Kind,
    string Description,
    string? ReferenceType,
    Guid? ReferenceId,
    BatchReviewItemResult Result,
    string? Comment,
    string? ReviewedBy,
    DateTimeOffset? ReviewedAtUtc);

public sealed record ElectronicSignatureDto(
    Guid Id,
    string SignerUserName,
    SignatureMeaning Meaning,
    string EntityType,
    Guid EntityId,
    string? Comment,
    DateTimeOffset SignedAtUtc,
    string Manifest,
    bool IsIntact);

public sealed record BatchReviewDto(
    BatchReviewSummaryDto Review,
    string? DecisionComment,
    IReadOnlyList<BatchReviewItemDto> Items,
    ElectronicSignatureDto? DecisionSignature,
    Guid Version);

/// <summary>Whether the signatures of a record are unbroken and still match the record.</summary>
public sealed record SignatureVerificationDto(
    string EntityType,
    Guid EntityId,
    int SignatureCount,
    bool ChainIntact,
    bool RecordUnchangedSinceLastSignature,
    IReadOnlyList<ElectronicSignatureDto> Signatures);
