using MES.Domain.Workforce;

namespace MES.Workforce;

public sealed record SkillDto(
    Guid Id,
    string Code,
    string Name,
    string? Category,
    string? Description,
    bool RequiresCertificate,
    int? ValidityMonths,
    bool IsActive,
    int QualifiedOperatorCount,
    Guid Version);

public sealed record SkillRequest(
    string Code,
    string Name,
    string? Category,
    string? Description,
    bool RequiresCertificate,
    int? ValidityMonths,
    Guid? Version = null);

public sealed record QualificationDto(
    Guid Id,
    Guid OperatorId,
    string EmployeeNumber,
    string OperatorName,
    Guid SkillId,
    string SkillCode,
    string SkillName,
    QualificationLevel Level,
    QualificationStatus Status,
    DateOnly QualifiedOn,
    DateOnly? ValidUntil,
    bool IsExpired,
    int? DaysUntilExpiry,
    string? CertificateNumber,
    string? TrainingReference,
    Guid? WorkCenterId,
    string? WorkCenterCode,
    string? Notes,
    string GrantedBy,
    DateTimeOffset GrantedAtUtc,
    string? RevokedBy,
    DateTimeOffset? RevokedAtUtc,
    string? RevokeReason);

/// <summary>Grants a qualification, or renews it when the operator already has one for the skill and work center.</summary>
public sealed record GrantQualificationRequest(
    Guid OperatorId,
    Guid SkillId,
    QualificationLevel Level,
    DateOnly? QualifiedOn,
    DateOnly? ValidUntil,
    string? CertificateNumber,
    string? TrainingReference,
    Guid? WorkCenterId,
    string? Notes);

public sealed record RevokeQualificationRequest(string? Reason);

public sealed record QualificationFilter(
    Guid? OperatorId,
    Guid? SkillId,
    bool ActiveOnly,
    int? ExpiringWithinDays);

/// <summary>One cell of the skill matrix.</summary>
public sealed record SkillMatrixCellDto(
    Guid SkillId,
    QualificationLevel? Level,
    bool IsValid,
    bool IsExpired,
    bool IsRevoked,
    DateOnly? ValidUntil,
    bool IsLimitedToWorkCenter);

public sealed record SkillMatrixRowDto(
    Guid OperatorId,
    string EmployeeNumber,
    string OperatorName,
    IReadOnlyList<SkillMatrixCellDto> Cells);

public sealed record SkillMatrixDto(
    IReadOnlyList<SkillDto> Skills,
    IReadOnlyList<SkillMatrixRowDto> Rows);

/// <summary>Production labor of one operator over a period, from the production reports.</summary>
public sealed record LaborReportRowDto(
    Guid? OperatorId,
    string EmployeeNumber,
    string OperatorName,
    int ReportCount,
    decimal GoodQuantity,
    decimal ScrapQuantity,
    decimal ReworkQuantity,
    decimal LaborMinutes,
    int OrderCount);

public sealed record LaborReportDto(
    DateTimeOffset FromUtc,
    DateTimeOffset ToUtc,
    IReadOnlyList<LaborReportRowDto> Rows);

/// <summary>Whether an operator may perform work that needs a skill (for example before dispatching).</summary>
public sealed record QualificationCheckDto(
    Guid OperatorId,
    string SkillCode,
    bool IsSkillControlled,
    bool IsQualified,
    string Message);
