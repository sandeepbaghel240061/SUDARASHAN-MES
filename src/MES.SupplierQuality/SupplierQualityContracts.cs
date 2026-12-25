using MES.Domain.SupplierQuality;

namespace MES.SupplierQuality;

public sealed record CreateScarRequest(string SupplierCode, Guid? NonconformanceId, string Title, string? Description, DateTimeOffset DueAtUtc);
public sealed record RecordScarResponseRequest(string RootCause, string SupplierAction);
public sealed record CloseScarRequest(bool WasEffective, string? Comment);
public sealed record CancelScarRequest(string Reason);
public sealed record ScarFilter(SupplierCorrectiveActionStatus? Status, string? SupplierCode, bool? Overdue);

public sealed record ScarDto(
    Guid Id,
    string Number,
    string SupplierCode,
    Guid? NonconformanceId,
    string Title,
    string? Description,
    SupplierCorrectiveActionStatus Status,
    DateTimeOffset RequestedAtUtc,
    string RequestedBy,
    DateTimeOffset DueAtUtc,
    bool IsOverdue,
    string? RootCause,
    string? SupplierAction,
    DateTimeOffset? ResponseReceivedAtUtc,
    bool? WasEffective,
    string? ClosingComment,
    DateTimeOffset? ClosedAtUtc);

public sealed record SupplierScorecardDto(
    string SupplierCode,
    string SupplierName,
    DateTimeOffset FromUtc,
    DateTimeOffset ToUtc,
    int LotsDecided,
    int LotsAccepted,
    int LotsAcceptedWithDeviation,
    int LotsRejected,
    decimal AcceptanceRatePercent,
    int Nonconformances,
    int OpenCorrectiveActions,
    int OverdueCorrectiveActions,
    decimal Score,
    string Rating);
