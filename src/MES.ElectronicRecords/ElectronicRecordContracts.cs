using MES.Domain.ElectronicRecords;

namespace MES.ElectronicRecords;

// ---- designing ------------------------------------------------------------------------------------

public sealed record SignatureDefinitionRequest(string Code, string? Description, bool EnforceSequence);

public sealed record SignatureStepRequest(
    string Code,
    string SignatureClass,
    string RoleName,
    int SequenceNumber,
    EmrSignatureTimeline Timeline,
    bool IsBlocking,
    string? Description);

public sealed record SignatureStepDto(
    Guid Id,
    string Code,
    string SignatureClass,
    string RoleName,
    int SequenceNumber,
    EmrSignatureTimeline Timeline,
    bool IsBlocking,
    string? Description);

public sealed record SignatureDefinitionDto(
    Guid Id,
    string Code,
    string? Description,
    bool EnforceSequence,
    IReadOnlyList<SignatureStepDto> Steps,
    Guid Version);

public sealed record EmrDefinitionRequest(
    string Code,
    string Name,
    string? Description,
    IReadOnlyList<string> KeyNames,
    string? Reference,
    int? RetentionDays);

public sealed record EmrRecordDefinitionRequest(
    string Name,
    string? Description,
    string BreakdownCode,
    bool ExceptionOnly,
    Guid? SignatureDefinitionId);

public sealed record EmrFieldDefinitionRequest(
    string Name,
    string? Description,
    EmrFieldType FieldType,
    bool AllowNull,
    bool AllowEdit);

public sealed record EmrFieldDefinitionDto(
    Guid Id,
    string Name,
    string? Description,
    EmrFieldType FieldType,
    bool AllowNull,
    bool AllowEdit);

public sealed record EmrRecordDefinitionDto(
    Guid Id,
    string Name,
    string? Description,
    string BreakdownCode,
    bool ExceptionOnly,
    Guid? SignatureDefinitionId,
    string? SignatureDefinitionCode,
    IReadOnlyList<EmrFieldDefinitionDto> Fields);

public sealed record EmrDefinitionSummaryDto(
    Guid Id,
    string Code,
    string Name,
    bool IsActive,
    int RecordCount,
    int ReportCount);

public sealed record EmrDefinitionDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    IReadOnlyList<string> KeyNames,
    string? Reference,
    int? RetentionDays,
    bool IsActive,
    int ReportCount,
    IReadOnlyList<EmrRecordDefinitionDto> Records,
    Guid Version);

// ---- reports --------------------------------------------------------------------------------------

public sealed record OpenEmrReportRequest(
    string DefinitionCode,
    IReadOnlyDictionary<string, string> KeyValues,
    string? Description,
    Guid? ProductionOrderId);

public sealed record SaveEmrRecordRequest(
    string RecordName,
    IReadOnlyDictionary<string, string?> Values,
    bool IsException = false);

/// <summary>What happened to a saved record. Saved is false when the record is only kept for exceptions.</summary>
public sealed record SaveEmrRecordResult(
    bool Saved,
    Guid? RecordId,
    EmrHeaderStatus HeaderStatus,
    bool BlocksProduction);

public sealed record CorrectEmrValueRequest(string FieldName, string? NewValue, string Reason, string Password);

public sealed record EmrAnnotationRequest(string Text, Guid? RecordId, string Password);

public sealed record EmrReasonRequest(string Reason, string Password);

public sealed record RequestEmrSignatureRequest(
    string SignatureClass,
    string RoleName,
    EmrSignatureTimeline Timeline,
    bool IsBlocking,
    string? Reason);

public sealed record SignEmrRequest(string Password, string? Comment);

public sealed record ChangeEmrStatusRequest(EmrHeaderStatus NewStatus, string Annotation, string Password);

public sealed record EmrReportFilter(EmrHeaderStatus? Status = null, string? DefinitionCode = null, Guid? ProductionOrderId = null);

public sealed record EmrReportSummaryDto(
    Guid Id,
    string Number,
    string DefinitionCode,
    string DefinitionName,
    string KeyText,
    string? OrderNumber,
    EmrHeaderStatus Status,
    int RecordCount,
    int OpenSignatureCount,
    string OpenedBy,
    DateTimeOffset OpenedAtUtc,
    DateTimeOffset? ClosedAtUtc,
    DateTimeOffset? RetainUntilUtc);

public sealed record EmrSignatureDto(
    Guid Id,
    string StepCode,
    string SignatureClass,
    string RoleName,
    int SequenceNumber,
    EmrSignatureTimeline Timeline,
    bool IsBlocking,
    bool IsRequested,
    string? Reason,
    EmrSignatureStatus Status,
    string? SignerUserName,
    DateTimeOffset? SignedAtUtc,
    string? Comment,
    bool IsIntact);

public sealed record EmrFieldValueDto(
    string FieldName,
    EmrFieldType FieldType,
    string? Value,
    bool AllowEdit,
    int CorrectionCount);

public sealed record EmrRecordDto(
    Guid Id,
    string Name,
    string BreakdownCode,
    bool IsException,
    EmrRecordStatus Status,
    string CreatedBy,
    DateTimeOffset CreatedAtUtc,
    IReadOnlyList<EmrFieldValueDto> Fields,
    IReadOnlyList<EmrSignatureDto> Signatures);

public sealed record EmrAnnotationDto(
    Guid Id,
    Guid? RecordId,
    EmrAnnotationKind Kind,
    string Text,
    string CreatedBy,
    DateTimeOffset CreatedAtUtc);

public sealed record EmrReportDto(
    EmrReportSummaryDto Summary,
    string? Description,
    IReadOnlyList<EmrRecordDto> Records,
    IReadOnlyList<EmrAnnotationDto> Annotations,
    Guid Version);

/// <summary>A signature that is waiting for someone.</summary>
public sealed record EmrSignOffItemDto(
    Guid HeaderId,
    string HeaderNumber,
    string DefinitionCode,
    string KeyText,
    EmrHeaderStatus HeaderStatus,
    Guid RecordId,
    string RecordName,
    Guid SignatureId,
    string SignatureClass,
    string RoleName,
    int SequenceNumber,
    EmrSignatureTimeline Timeline,
    bool IsBlocking,
    string? Reason);

/// <summary>A record that was saved as an exception.</summary>
public sealed record EmrExceptionItemDto(
    Guid HeaderId,
    string HeaderNumber,
    string KeyText,
    EmrHeaderStatus HeaderStatus,
    Guid RecordId,
    string RecordName,
    EmrRecordStatus RecordStatus,
    string CreatedBy,
    DateTimeOffset CreatedAtUtc,
    int OpenSignatureCount);

/// <summary>Whether the production that depends on the report may continue.</summary>
public sealed record EmrProductionGateDto(Guid HeaderId, string HeaderNumber, bool CanContinue, IReadOnlyList<string> OpenSignatures);

public sealed record EmrIntegrityDto(
    Guid HeaderId,
    string HeaderNumber,
    int RecordsChecked,
    int SignaturesChecked,
    bool IsIntact,
    IReadOnlyList<string> Problems);
