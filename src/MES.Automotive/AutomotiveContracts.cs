using MES.Domain.Automotive;

namespace MES.Automotive;

// ---- FMEA ---------------------------------------------------------------------------------------

public sealed record FmeaStudyRequest(
    string Code,
    string Name,
    FmeaType Type,
    Guid? ProductId,
    string? Team,
    string? Description);

public sealed record FmeaHeaderRequest(string Name, string? Team, string? Description);

public sealed record FmeaLineRequest(
    string ItemOrStep,
    string? FunctionOrRequirement,
    string FailureMode,
    string? Effect,
    string? Cause,
    int Severity,
    int Occurrence,
    int Detection,
    string? PreventionControl,
    string? DetectionControl,
    string? SpecialCharacteristic);

public sealed record FmeaPlanActionRequest(string? RecommendedAction, string? Responsible, DateOnly? TargetDate);

public sealed record FmeaCompleteActionRequest(
    string ActionTaken,
    DateOnly? CompletedOn,
    int NewSeverity,
    int NewOccurrence,
    int NewDetection);

public sealed record FmeaStudySummaryDto(
    Guid Id,
    string Code,
    string Name,
    FmeaType Type,
    FmeaStatus Status,
    int Revision,
    Guid? ProductId,
    string? ProductCode,
    int LineCount,
    int HighPriorityLineCount,
    int HighestRpn,
    string? ReleasedBy,
    DateTimeOffset? ReleasedAtUtc);

public sealed record FmeaLineDto(
    Guid Id,
    int LineNumber,
    string ItemOrStep,
    string? FunctionOrRequirement,
    string FailureMode,
    string? Effect,
    string? Cause,
    int Severity,
    int Occurrence,
    int Detection,
    int Rpn,
    ActionPriority Priority,
    string? PreventionControl,
    string? DetectionControl,
    string? SpecialCharacteristic,
    string? RecommendedAction,
    string? Responsible,
    DateOnly? TargetDate,
    string? ActionTaken,
    DateOnly? ActionCompletedOn,
    int? NewSeverity,
    int? NewOccurrence,
    int? NewDetection,
    int RemainingRpn,
    ActionPriority RemainingPriority);

public sealed record FmeaStudyDto(
    FmeaStudySummaryDto Study,
    string? Team,
    string? Description,
    IReadOnlyList<FmeaLineDto> Lines,
    Guid Version);

// ---- PPAP ---------------------------------------------------------------------------------------

public sealed record PpapSubmissionRequest(
    Guid ProductId,
    Guid? CustomerId,
    string PartRevision,
    PpapSubmissionLevel Level,
    PpapReason Reason,
    string? Notes);

public sealed record PpapElementRequest(
    PpapElementStatus Status,
    string? Reference,
    string? Comment,
    Guid? FmeaStudyId);

public sealed record PpapDecisionRequest(PpapStatus Decision, string? Comment, DateOnly? InterimExpiresOn);

public sealed record PpapFilter(PpapStatus? Status = null, Guid? ProductId = null);

public sealed record PpapElementDto(
    PpapElementType Type,
    bool IsRequired,
    PpapElementStatus Status,
    string? Reference,
    string? Comment,
    Guid? FmeaStudyId);

public sealed record PpapSummaryDto(
    Guid Id,
    string Number,
    Guid ProductId,
    string? ProductCode,
    Guid? CustomerId,
    string PartRevision,
    PpapSubmissionLevel Level,
    PpapReason Reason,
    PpapStatus Status,
    int OpenRequiredElementCount,
    string? SubmittedBy,
    DateTimeOffset? SubmittedAtUtc,
    string? DecidedBy,
    DateTimeOffset? DecidedAtUtc,
    DateOnly? InterimExpiresOn,
    bool MayShip);

public sealed record PpapSubmissionDto(
    PpapSummaryDto Submission,
    string? Notes,
    string PreparedBy,
    string? DecisionComment,
    IReadOnlyList<PpapElementDto> Elements,
    Guid Version);
