using MES.Domain.Containment;

namespace MES.Operations;

// ---- cockpit --------------------------------------------------------------------------------------

public sealed record CockpitTileDto(string Area, string Label, int Count, string Severity, string Route);

public sealed record CockpitDto(DateTimeOffset GeneratedAtUtc, IReadOnlyList<CockpitTileDto> Tiles);

// ---- containment ----------------------------------------------------------------------------------

public sealed record OpenContainmentRequest(
    string Title,
    string Reason,
    string? MaterialCode,
    string? LotNumber,
    string? ProductionOrderNumber);

public sealed record AddContainmentActionRequest(ContainmentActionKind Kind, string Description, string? AssignedTo, DateTimeOffset? DueAtUtc);

public sealed record CompleteContainmentActionRequest(string? ResultNote);

public sealed record CloseContainmentRequest(string Note);

public sealed record ContainmentActionDto(
    Guid Id,
    ContainmentActionKind Kind,
    string Description,
    string? AssignedTo,
    DateTimeOffset? DueAtUtc,
    bool IsDone,
    bool IsOverdue,
    string? CompletedBy,
    DateTimeOffset? CompletedAtUtc,
    string? ResultNote);

public sealed record ContainmentCaseDto(
    Guid Id,
    string Number,
    string Title,
    string Reason,
    string? MaterialCode,
    string? LotNumber,
    string? ProductionOrderNumber,
    ContainmentStatus Status,
    string OpenedBy,
    DateTimeOffset OpenedAtUtc,
    string? ClosedBy,
    DateTimeOffset? ClosedAtUtc,
    string? ClosingNote,
    IReadOnlyList<ContainmentActionDto> Actions);

// ---- compliance reports ---------------------------------------------------------------------------

public sealed record CountByNameDto(string Name, int Count);

public sealed record SignatureChainDto(int Signatures, int BrokenLinks, bool IsIntact);

public sealed record Part11ReportDto(
    DateTimeOffset FromUtc,
    DateTimeOffset ToUtc,
    int AuditEntries,
    IReadOnlyList<CountByNameDto> AuditByAction,
    IReadOnlyList<CountByNameDto> AuditByUser,
    IReadOnlyList<CountByNameDto> SignaturesByMeaning,
    SignatureChainDto SignatureChain,
    int SuccessfulLogins,
    int FailedLogins,
    int LockedOutLogins,
    int SessionsCreated,
    IReadOnlyList<string> Findings);

public sealed record DataSubjectEntryDto(
    DateTimeOffset OccurredAtUtc,
    string Action,
    string EntityType,
    string EntityId,
    string? Reason);

public sealed record DataSubjectReportDto(
    string UserName,
    DateTimeOffset GeneratedAtUtc,
    IReadOnlyList<CountByNameDto> RecordsHoldingTheName,
    IReadOnlyList<DataSubjectEntryDto> AuditTrail,
    int AuditTrailTotal,
    string RetentionNote);
