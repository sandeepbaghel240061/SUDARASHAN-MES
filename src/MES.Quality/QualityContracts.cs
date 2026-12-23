using MES.Domain.Engineering;
using MES.Domain.Inventory;
using MES.Domain.Quality;

namespace MES.Quality;

// ---- defect catalog and sampling plans ----------------------------------------------------------

public sealed record DefectCodeDto(
    Guid Id,
    string Code,
    string Name,
    string? Category,
    DefectSeverity DefaultSeverity,
    string? Description,
    bool IsActive,
    Guid Version);

public sealed record DefectCodeRequest(
    string Code,
    string Name,
    string? Category,
    DefectSeverity DefaultSeverity,
    string? Description,
    Guid? Version = null);

public sealed record SamplingPlanRowDto(int FromLotSize, int? ToLotSize, int SampleSize, int AcceptanceNumber);

public sealed record SamplingPlanDto(
    Guid Id,
    string Code,
    string Name,
    SamplingMethod Method,
    int? FixedSampleSize,
    decimal? SamplePercent,
    int AcceptanceNumber,
    string? Description,
    bool IsActive,
    IReadOnlyList<SamplingPlanRowDto> Rows,
    Guid Version);

public sealed record SamplingPlanRequest(
    string Code,
    string Name,
    SamplingMethod Method,
    int? FixedSampleSize,
    decimal? SamplePercent,
    int AcceptanceNumber,
    string? Description,
    IReadOnlyList<SamplingPlanRowDto>? Rows,
    Guid? Version = null);

public sealed record SampleSpecificationDto(int LotSize, int SampleSize, int AcceptanceNumber, int RejectionNumber);

// ---- inspection plans ---------------------------------------------------------------------------

public sealed record InspectionPlanSummaryDto(
    Guid Id,
    string Code,
    int PlanVersion,
    string Name,
    InspectionType InspectionType,
    InspectionPlanStatus Status,
    Guid MaterialId,
    string MaterialCode,
    string MaterialName,
    Guid? SupplierId,
    string? SupplierName,
    Guid? PlantId,
    string? PlantCode,
    int CharacteristicCount,
    string LastEditedBy,
    string? ReleasedBy,
    DateTimeOffset? ReleasedAtUtc,
    Guid Version);

public sealed record InspectionCharacteristicDto(
    Guid Id,
    int Sequence,
    string Name,
    CharacteristicType Type,
    decimal? NominalValue,
    decimal? LowerLimit,
    decimal? UpperLimit,
    Guid? UomId,
    string? UomCode,
    Guid? SamplingPlanId,
    string? SamplingPlanCode,
    DefectSeverity Severity,
    bool IsMandatory,
    bool IsSpcRelevant,
    string? InspectionMethod,
    string? Instructions);

public sealed record InspectionPlanDetailDto(
    InspectionPlanSummaryDto Plan,
    string? Description,
    IReadOnlyList<InspectionCharacteristicDto> Characteristics);

public sealed record InspectionPlanRequest(
    string Code,
    string Name,
    InspectionType InspectionType,
    Guid MaterialId,
    Guid? SupplierId,
    Guid? PlantId,
    string? Description);

public sealed record InspectionPlanHeaderRequest(string Name, string? Description, Guid? Version = null);

public sealed record InspectionCharacteristicRequest(
    int? Sequence,
    string Name,
    CharacteristicType Type,
    decimal? NominalValue,
    decimal? LowerLimit,
    decimal? UpperLimit,
    Guid? UomId,
    Guid? SamplingPlanId,
    DefectSeverity Severity = DefectSeverity.Major,
    bool IsMandatory = true,
    bool IsSpcRelevant = false,
    string? InspectionMethod = null,
    string? Instructions = null);

public sealed record InspectionPlanFilter(
    Guid? MaterialId,
    InspectionType? InspectionType,
    InspectionPlanStatus? Status);

// ---- inspection lots ----------------------------------------------------------------------------

public sealed record InspectionLotSummaryDto(
    Guid Id,
    string Number,
    InspectionType InspectionType,
    InspectionLotStatus Status,
    InspectionVerdict? Verdict,
    UsageDecision? Decision,
    Guid MaterialId,
    string MaterialCode,
    string MaterialName,
    Guid? MaterialLotId,
    string? LotNumber,
    LotStatus? LotStatus,
    Guid? ProductionOrderId,
    string? OrderNumber,
    Guid? SupplierId,
    string? SupplierName,
    Guid? PlantId,
    decimal LotQuantity,
    string? UomCode,
    string? PlanCode,
    int? PlanVersion,
    string? Reference,
    int RecordedCount,
    int CharacteristicCount,
    DateTimeOffset CreatedOnUtc,
    string CreatedByName,
    string? DecidedBy,
    DateTimeOffset? DecidedAtUtc,
    Guid Version);

public sealed record MeasurementDto(
    Guid Id,
    string CharacteristicName,
    int SampleNumber,
    decimal? Value,
    bool IsConforming,
    string? SerialNumber,
    string? Comment,
    bool IsValid,
    DateTimeOffset RecordedAtUtc,
    string RecordedBy,
    bool IsArchived);

public sealed record InspectionResultDto(
    Guid Id,
    int Sequence,
    string Name,
    CharacteristicType Type,
    decimal? NominalValue,
    decimal? LowerLimit,
    decimal? UpperLimit,
    string? UomCode,
    DefectSeverity Severity,
    bool IsMandatory,
    bool IsSpcRelevant,
    string? InspectionMethod,
    string? Instructions,
    int SampleSize,
    int AcceptanceNumber,
    int InspectedCount,
    int DefectiveCount,
    decimal? MeanValue,
    decimal? MinimumValue,
    decimal? MaximumValue,
    InspectionVerdict? Verdict,
    Guid? DefectCodeId,
    string? DefectCode,
    string? Comment,
    string? RecordedBy,
    DateTimeOffset? RecordedAtUtc,
    int ResetCount,
    string? LastResetReason,
    IReadOnlyList<MeasurementDto> Measurements);

public sealed record InspectionLotDetailDto(
    InspectionLotSummaryDto Lot,
    string? DecisionReason,
    string? CancelReason,
    Guid? NonconformanceId,
    string? NonconformanceNumber,
    IReadOnlyList<InspectionResultDto> Results);

public sealed record InspectionLotFilter(
    InspectionLotStatus? Status = null,
    InspectionType? InspectionType = null,
    Guid? MaterialId = null,
    Guid? MaterialLotId = null,
    Guid? ProductionOrderId = null,
    bool OpenOnly = false);

/// <summary>A manual inspection lot (for example an in-process inspection of a production order, or a re-inspection).</summary>
public sealed record CreateInspectionLotRequest(
    InspectionType InspectionType,
    Guid MaterialId,
    Guid InspectionPlanId,
    decimal LotQuantity,
    Guid? MaterialLotId,
    Guid? ProductionOrderId,
    Guid? PlantId,
    string? Reference);

public sealed record RecordMeasurementsRequest(
    IReadOnlyList<decimal> Values,
    IReadOnlyList<string?>? SerialNumbers,
    Guid? DefectCodeId,
    string? Comment);

public sealed record RecordAttributeRequest(int InspectedCount, int DefectiveCount, Guid? DefectCodeId, string? Comment);

public sealed record UsageDecisionRequest(UsageDecision Decision, string? Reason, Guid? Version = null, string? ReasonCode = null);

// ---- operation checkpoints ----------------------------------------------------------------------

/// <summary>State of a routing quality checkpoint on one order operation.</summary>
public enum CheckpointState
{
    /// <summary>No result yet.</summary>
    Missing = 1,
    /// <summary>The latest result conforms.</summary>
    Passed = 2,
    /// <summary>The latest result does not conform.</summary>
    Failed = 3,
}

public sealed record OperationCheckpointDto(
    Guid CheckpointId,
    int Sequence,
    string Characteristic,
    CheckpointType Type,
    decimal? NominalValue,
    decimal? LowerLimit,
    decimal? UpperLimit,
    string? UomCode,
    string? SamplingRule,
    bool IsMandatory,
    bool BlocksCompletion,
    string? Instructions,
    int RecordedCount,
    CheckpointState State,
    decimal? LastValue,
    DateTimeOffset? LastRecordedAtUtc,
    string? LastRecordedBy);

public sealed record OperationCheckpointsDto(
    Guid OrderOperationId,
    Guid ProductionOrderId,
    string OrderNumber,
    int OperationNumber,
    string OperationName,
    bool CanFinish,
    IReadOnlyList<string> BlockingReasons,
    IReadOnlyList<OperationCheckpointDto> Checkpoints,
    IReadOnlyList<MeasurementDto> RecentResults);

public sealed record CheckpointResultRequest(
    Guid CheckpointId,
    decimal? Value,
    bool? Passed,
    string? SerialNumber,
    Guid? DefectCodeId,
    string? Comment);

// ---- nonconformances ----------------------------------------------------------------------------

public sealed record NonconformanceSummaryDto(
    Guid Id,
    string Number,
    string Title,
    NonconformanceSource Source,
    DefectSeverity Severity,
    NonconformanceStatus Status,
    NonconformanceDisposition? Disposition,
    Guid? DefectCodeId,
    string? DefectCode,
    Guid? MaterialId,
    string? MaterialCode,
    Guid? MaterialLotId,
    string? LotNumber,
    Guid? ProductionOrderId,
    string? OrderNumber,
    Guid? SupplierId,
    string? SupplierName,
    decimal? AffectedQuantity,
    DateTimeOffset ReportedAtUtc,
    string ReportedBy,
    Guid? CorrectiveActionId,
    string? CorrectiveActionNumber,
    Guid Version);

public sealed record NonconformanceDetailDto(
    NonconformanceSummaryDto Nonconformance,
    string? Description,
    string? ContainmentAction,
    Guid? PlantId,
    string? MaterialName,
    LotStatus? LotStatus,
    Guid? SerialUnitId,
    string? SerialNumber,
    Guid? OrderOperationId,
    Guid? InspectionLotId,
    string? InspectionLotNumber,
    Guid? CustomerId,
    string? CustomerName,
    string? DispositionReason,
    string? DispositionedBy,
    DateTimeOffset? DispositionedAtUtc,
    string? ClosingComment,
    string? ClosedBy,
    DateTimeOffset? ClosedAtUtc,
    bool RequiresCorrectiveAction);

public sealed record RaiseNonconformanceRequest(
    string Title,
    string? Description,
    NonconformanceSource Source,
    DefectSeverity? Severity,
    Guid? DefectCodeId,
    Guid? PlantId,
    Guid? MaterialId,
    Guid? MaterialLotId,
    Guid? SerialUnitId,
    Guid? ProductionOrderId,
    Guid? OrderOperationId,
    Guid? SupplierId,
    Guid? CustomerId,
    decimal? AffectedQuantity,
    string? ContainmentAction,
    bool BlockLot = false,
    string? ReasonCode = null);

public sealed record UpdateNonconformanceRequest(
    string Title,
    string? Description,
    DefectSeverity Severity,
    Guid? DefectCodeId,
    decimal? AffectedQuantity,
    string? ContainmentAction,
    Guid? Version = null);

public sealed record DispositionRequest(NonconformanceDisposition Disposition, string? Reason);

public sealed record CommentRequest(string? Comment);

public sealed record LinkCorrectiveActionRequest(Guid CorrectiveActionId);

public sealed record NonconformanceFilter(
    NonconformanceStatus? Status = null,
    DefectSeverity? Severity = null,
    NonconformanceSource? Source = null,
    Guid? MaterialLotId = null,
    Guid? ProductionOrderId = null,
    Guid? SupplierId = null,
    Guid? CorrectiveActionId = null,
    bool OpenOnly = false);

// ---- corrective and preventive actions (8D) -----------------------------------------------------

public sealed record CapaSummaryDto(
    Guid Id,
    string Number,
    CorrectiveActionType Type,
    string Title,
    CorrectiveActionStatus Status,
    string Owner,
    DateOnly? DueDate,
    bool IsOverdue,
    int ActionCount,
    int OpenActionCount,
    int NonconformanceCount,
    DateTimeOffset OpenedAtUtc,
    DateTimeOffset? ClosedAtUtc,
    Guid Version);

public sealed record RootCauseDto(
    Guid Id,
    RootCauseMethod Method,
    CauseCategory? Category,
    string Description,
    string? WhyChain,
    bool IsConfirmed);

public sealed record CapaActionDto(
    Guid Id,
    CapaActionType Type,
    string Description,
    string Responsible,
    DateOnly? DueDate,
    CapaActionStatus Status,
    string? Result,
    string? CompletedBy,
    DateTimeOffset? CompletedAtUtc,
    bool IsOverdue);

public sealed record CapaDetailDto(
    CapaSummaryDto Capa,
    string? Source,
    Guid? PlantId,
    string OpenedBy,
    string? TeamMembers,
    string? ProblemStatement,
    string? ContainmentSummary,
    string? RootCauseSummary,
    string? PreventRecurrence,
    string? EffectivenessEvidence,
    string? VerifiedBy,
    DateTimeOffset? VerifiedAtUtc,
    string? CancelReason,
    IReadOnlyList<RootCauseDto> RootCauses,
    IReadOnlyList<CapaActionDto> Actions,
    IReadOnlyList<NonconformanceSummaryDto> Nonconformances);

public sealed record CreateCapaRequest(
    CorrectiveActionType Type,
    string Title,
    string? Source,
    Guid? PlantId,
    string? Owner,
    DateOnly? DueDate,
    IReadOnlyList<Guid>? NonconformanceIds);

public sealed record UpdateCapaRequest(
    string Title,
    string? Source,
    string Owner,
    DateOnly? DueDate,
    string? TeamMembers,
    string? ProblemStatement,
    string? ContainmentSummary,
    string? RootCauseSummary,
    string? PreventRecurrence,
    Guid? Version = null);

public sealed record RootCauseRequest(
    RootCauseMethod Method,
    CauseCategory? Category,
    string Description,
    string? WhyChain,
    bool IsConfirmed);

public sealed record ConfirmRootCauseRequest(bool IsConfirmed);

public sealed record CapaActionRequest(CapaActionType Type, string Description, string Responsible, DateOnly? DueDate);

public sealed record CapaActionResultRequest(string? Result);

public sealed record VerifyCapaRequest(bool IsEffective, string? Evidence);

public sealed record CapaFilter(
    CorrectiveActionStatus? Status = null,
    bool OpenOnly = false,
    bool OverdueOnly = false,
    string? Owner = null);

// ---- SPC ------------------------------------------------------------------------------------------

/// <summary>A characteristic that has data for statistical process control.</summary>
public sealed record SpcCharacteristicOptionDto(
    string Kind,
    Guid Id,
    string Label,
    CharacteristicType Type,
    decimal? LowerLimit,
    decimal? UpperLimit,
    decimal? NominalValue);

public sealed record SpcRequest(
    Guid? InspectionCharacteristicId,
    Guid? QualityCheckpointId,
    int SubgroupSize = 1,
    DateTimeOffset? FromUtc = null,
    DateTimeOffset? ToUtc = null,
    int MaximumValues = 500);

public sealed record SpcAnalysisDto(
    string Title,
    CharacteristicType Type,
    decimal? LowerLimit,
    decimal? UpperLimit,
    decimal? NominalValue,
    int ValueCount,
    int ArchivedValueCount,
    VariableChartAnalysis? Variable,
    ControlChart? Proportion,
    string? Message);

// ---- dashboard ------------------------------------------------------------------------------------

public sealed record DefectCountDto(Guid? DefectCodeId, string Code, string Name, int Count);

public sealed record SupplierQualityDto(
    Guid SupplierId,
    string SupplierName,
    int InspectionLots,
    int Accepted,
    int Rejected,
    int Nonconformances,
    decimal? AcceptanceRatePercent);

public sealed record QualityDashboardDto(
    int PeriodDays,
    int OpenInspectionLots,
    int AwaitingDecision,
    int DecidedInPeriod,
    int AcceptedInPeriod,
    int RejectedInPeriod,
    decimal? AcceptanceRatePercent,
    int OpenNonconformances,
    int OpenCriticalNonconformances,
    int NonconformancesInPeriod,
    int OpenCapas,
    int OverdueCapas,
    decimal? GoodRatePercent,
    IReadOnlyList<DefectCountDto> TopDefects,
    IReadOnlyList<SupplierQualityDto> Suppliers,
    IReadOnlyList<InspectionLotSummaryDto> WaitingInspections);

/// <summary>Quality records of one material lot (shown on the lot page).</summary>
public sealed record LotQualityDto(
    IReadOnlyList<InspectionLotSummaryDto> InspectionLots,
    IReadOnlyList<NonconformanceSummaryDto> Nonconformances);
