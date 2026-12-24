using MES.Domain.Rework;

namespace MES.Rework;

public sealed record ReportReworkRequest(
    string ProblemDescription,
    decimal Quantity,
    string? ReasonCode,
    string? ProductionOrderNumber,
    string? MaterialCode,
    string? SerialNumber,
    string? LotNumber,
    int? MaximumAttempts);

public sealed record DecideReworkRequest(ReworkDisposition Disposition, string? Notes, IReadOnlyList<string>? Steps);

public sealed record CompleteReworkStepRequest(string? ResultNotes);

public sealed record ReinspectReworkRequest(bool Passed, string? Notes);

public sealed record CancelReworkRequest(string Reason);

public sealed record ReworkFilter(ReworkStatus? Status, string? ProductionOrderNumber, string? SerialNumber);

public sealed record ReworkStepDto(
    Guid Id,
    int AttemptNumber,
    int Sequence,
    string Instruction,
    bool IsDone,
    DateTimeOffset? CompletedAtUtc,
    string? CompletedBy,
    string? ResultNotes);

public sealed record ReworkOrderDto(
    Guid Id,
    string Number,
    ReworkStatus Status,
    ReworkDisposition? Disposition,
    string ProblemDescription,
    decimal Quantity,
    string? ReasonCode,
    string? ProductionOrderNumber,
    string? MaterialCode,
    string? SerialNumber,
    string? LotNumber,
    int AttemptNumber,
    int MaximumAttempts,
    string? DispositionNotes,
    string? DecidedBy,
    DateTimeOffset? DecidedAtUtc,
    string ReportedBy,
    DateTimeOffset ReportedAtUtc,
    DateTimeOffset? ClosedAtUtc,
    string? ClosingNotes,
    IReadOnlyList<ReworkStepDto> Steps);

public sealed record ReworkSummaryDto(
    int Open,
    int InProgress,
    int AwaitingReinspection,
    int Completed,
    int Scrapped,
    int Cancelled,
    int WithMoreThanOneAttempt,
    decimal ScrappedQuantity,
    decimal CompletedQuantity,
    IReadOnlyList<ReworkReasonCountDto> TopReasons);

public sealed record ReworkReasonCountDto(string ReasonCode, int Orders, decimal Quantity);
