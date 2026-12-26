using MES.Domain.ShopSupport;

namespace MES.ShopSupport;

// ---- time and labor -------------------------------------------------------------------------------

public sealed record CreateActivityCodeRequest(string Code, string Name, bool IsProductive);

public sealed record ActivityCodeDto(Guid Id, string Code, string Name, bool IsProductive, bool IsActive);

/// <summary>Clock in on an activity (indirect time) or on a production order. Clocking in while already in switches over.</summary>
public sealed record ClockInRequest(Guid? ActivityCodeId, string? ProductionOrderNumber, Guid? PlantId);

public sealed record CorrectAttendanceRequest(DateTimeOffset ClockInUtc, DateTimeOffset ClockOutUtc, string Reason);

public sealed record AttendanceFilter(string? UserName = null, AttendanceStatus? Status = null, DateTimeOffset? FromUtc = null, DateTimeOffset? ToUtc = null);

public sealed record AttendanceDto(
    Guid Id,
    string UserName,
    Guid? ActivityCodeId,
    string? ActivityCode,
    string? ActivityName,
    bool IsProductive,
    string? ProductionOrderNumber,
    DateTimeOffset ClockInUtc,
    DateTimeOffset? ClockOutUtc,
    decimal Minutes,
    AttendanceStatus Status,
    string? ApprovedBy,
    string? CorrectionReason);

/// <summary>Working time of one person in a period: direct (productive) and indirect minutes.</summary>
public sealed record TimesheetRowDto(string UserName, decimal ProductiveMinutes, decimal IndirectMinutes, decimal TotalMinutes, int RecordCount, int UnapprovedCount);

// ---- label printing -------------------------------------------------------------------------------

public sealed record CreatePrinterRequest(string Code, string Name, LabelLanguage Language, string? Host, int? Port);

public sealed record PrinterDto(Guid Id, string Code, string Name, LabelLanguage Language, string? Host, int? Port, bool IsActive);

public sealed record CreateTemplateRequest(string Code, string Name, LabelSubject Subject, LabelLanguage Language, string Body);

public sealed record TemplateDto(Guid Id, string Code, string Name, LabelSubject Subject, LabelLanguage Language, string Body, IReadOnlyList<string> Fields, bool IsActive);

/// <summary>
/// Print or preview a label. <c>SubjectKey</c> is the lot number, serial number, location code or handling unit number;
/// for a free label the fields come from <c>Values</c>. Values given in the request override the looked-up ones.
/// </summary>
public sealed record PrintLabelRequest(string TemplateCode, string? PrinterCode, string? SubjectKey, IReadOnlyDictionary<string, string>? Values, int Copies = 1);

public sealed record LabelPreviewDto(string TemplateCode, string Content, IReadOnlyList<string> MissingFields);

public sealed record PrintJobDto(Guid Id, string TemplateCode, string PrinterCode, string SubjectKey, int Copies, LabelJobStatus Status, string? Error, string RequestedBy, DateTimeOffset CreatedAtUtc, string Content);

// ---- issues ---------------------------------------------------------------------------------------

public sealed record ReportIssueRequest(
    string Title,
    string? Description,
    IssueCategory Category,
    IssueSeverity Severity,
    Guid? PlantId = null,
    string? ProductionOrderNumber = null,
    string? EquipmentCode = null);

public sealed record AssignIssueRequest(string Assignee);

public sealed record ResolveIssueRequest(string Resolution);

public sealed record CommentIssueRequest(string Text);

public sealed record IssueFilter(IssueStatus? Status = null, IssueSeverity? Severity = null, IssueCategory? Category = null, string? AssignedTo = null, bool OverdueOnly = false);

public sealed record IssueCommentDto(string Author, string Text, DateTimeOffset AtUtc);

public sealed record IssueDto(
    Guid Id,
    string Number,
    string Title,
    string? Description,
    IssueCategory Category,
    IssueSeverity Severity,
    IssueStatus Status,
    string ReportedBy,
    string? AssignedTo,
    string? ProductionOrderNumber,
    string? EquipmentCode,
    DateTimeOffset ReportedAtUtc,
    DateTimeOffset DueUtc,
    bool IsOverdue,
    DateTimeOffset? ResolvedAtUtc,
    string? Resolution,
    int EscalationLevel,
    IReadOnlyList<IssueCommentDto> Comments);

public sealed record IssueOverviewDto(int Open, int InProgress, int Overdue, int Critical, int Escalated);
