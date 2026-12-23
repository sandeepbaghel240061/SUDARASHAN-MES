using MES.Domain.Quality;
using MES.Domain.ReasonCodes;

namespace MES.ReasonCodes;

public sealed record ReasonCodeTranslationDto(string Culture, string Name, string? Description);

public sealed record ReasonCodeDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    ReasonCategory Category,
    Guid? ParentId,
    string? ParentCode,
    IReadOnlyList<ReasonContext> Contexts,
    DefectSeverity Severity,
    bool RequiresComment,
    bool IsActive,
    DateTimeOffset? RetiredAtUtc,
    ReasonQualityAction QualityAction,
    Guid? QualityDefectCodeId,
    decimal QualityMinimumQuantity,
    IReadOnlyList<ReasonCodeTranslationDto> Translations,
    int UsageCount,
    Guid Version);

public sealed record ReasonCodeFilter(
    ReasonCategory? Category,
    ReasonContext? Context,
    bool ActiveOnly,
    string? Culture);

/// <summary>A reason code as a picker shows it: the name in the person's language and what the code asks for.</summary>
public sealed record ReasonCodeChoiceDto(
    Guid Id,
    string Code,
    string Name,
    string Path,
    ReasonCategory Category,
    bool RequiresComment,
    bool HasQualityRule);

public sealed record CreateReasonCodeRequest(
    string Code,
    string Name,
    string? Description,
    ReasonCategory Category,
    Guid? ParentId,
    IReadOnlyList<ReasonContext> Contexts,
    DefectSeverity Severity,
    bool RequiresComment,
    ReasonQualityAction QualityAction = ReasonQualityAction.None,
    Guid? QualityDefectCodeId = null,
    decimal QualityMinimumQuantity = 0);

public sealed record UpdateReasonCodeRequest(
    string Name,
    string? Description,
    ReasonCategory Category,
    Guid? ParentId,
    IReadOnlyList<ReasonContext> Contexts,
    DefectSeverity Severity,
    bool RequiresComment,
    ReasonQualityAction QualityAction,
    Guid? QualityDefectCodeId,
    decimal QualityMinimumQuantity,
    Guid? Version = null);

public sealed record ReasonCodeTranslationRequest(string Culture, string? Name, string? Description);

public sealed record ReasonCodeActiveRequest(bool IsActive);

public sealed record SeedDefaultsResult(int Created, int AlreadyThere);

// ---- recorded reasons ---------------------------------------------------------------------------------

public sealed record ReasonUsageDto(
    Guid Id,
    Guid ReasonCodeId,
    string Code,
    string Name,
    ReasonCategory Category,
    string? ParentCode,
    ReasonContext Context,
    DateTimeOffset OccurredAtUtc,
    string RecordedBy,
    string? Comment,
    decimal? Quantity,
    decimal? Minutes,
    Guid? PlantId,
    Guid? MaterialId,
    Guid? MaterialLotId,
    Guid? ProductionOrderId,
    Guid? MachineId,
    Guid? MaintenanceWorkOrderId,
    Guid? NonconformanceId,
    string? NonconformanceNumber,
    bool IsArchived);

public sealed record ReasonUsageFilter(
    ReasonCategory? Category,
    ReasonContext? Context,
    Guid? ReasonCodeId,
    Guid? PlantId,
    Guid? MachineId,
    Guid? MaterialId,
    Guid? ProductionOrderId,
    Guid? NonconformanceId,
    DateTimeOffset? FromUtc,
    DateTimeOffset? ToUtc,
    bool OnlyWithQualityCase = false);

public sealed record ParetoRequest(
    DateTimeOffset? FromUtc,
    DateTimeOffset? ToUtc,
    ReasonCategory? Category,
    ReasonContext? Context,
    Guid? PlantId,
    Guid? MachineId,
    Guid? MaterialId,
    ReasonMeasure Measure,
    bool GroupByParent,
    int Top);

public sealed record ParetoItemDto(
    string Code,
    string Name,
    decimal Value,
    decimal Percent,
    decimal CumulativePercent,
    int Occurrences,
    int QualityCases);

public sealed record ParetoDto(
    ReasonMeasure Measure,
    decimal Total,
    int TotalOccurrences,
    bool IncludesArchive,
    IReadOnlyList<ParetoItemDto> Items);

/// <summary>Reasons of one module (context) side by side: how the shared catalog is used across the plant.</summary>
public sealed record ContextSummaryDto(
    ReasonContext Context,
    string Module,
    int Occurrences,
    decimal Quantity,
    decimal Minutes,
    int QualityCases,
    string? TopReasonCode,
    string? TopReasonName);

// ---- machine stops ----------------------------------------------------------------------------------

/// <summary>A period in which a machine was down or idle, with the reason when one was given.</summary>
public sealed record DowntimePeriodDto(
    Guid StateRecordId,
    Guid MachineId,
    string MachineCode,
    string State,
    DateTimeOffset StartUtc,
    DateTimeOffset? EndUtc,
    decimal Minutes,
    string? ReasonCode,
    string? ReasonName);

public sealed record AssignDowntimeReasonRequest(
    Guid StateRecordId,
    string ReasonCode,
    string? Comment);

// ---- import of old free text ---------------------------------------------------------------------------

public sealed record LegacyImportResult(
    int CodesCreated,
    int UsagesCreated,
    int AlreadyImported);
