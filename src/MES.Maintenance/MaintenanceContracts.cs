using MES.Domain.Engineering;
using MES.Domain.Maintenance;
using MES.Domain.MasterData;

namespace MES.Maintenance;

/// <summary>An equipment item or tool as shown next to plans, work orders and calibrations.</summary>
public sealed record MaintenanceTargetDto(
    Guid? EquipmentId,
    Guid? ToolId,
    string Code,
    string Name,
    string Kind);

// ---- maintenance plans --------------------------------------------------------------------------

public sealed record MaintenanceTaskDto(
    Guid Id,
    int Sequence,
    string Description,
    bool RequiresMeasurement,
    string? Unit,
    decimal? LowerLimit,
    decimal? UpperLimit);

public sealed record MaintenanceTaskRequest(
    string Description,
    bool RequiresMeasurement,
    string? Unit,
    decimal? LowerLimit,
    decimal? UpperLimit);

public sealed record SparePartLineDto(
    Guid MaterialId,
    string MaterialCode,
    string MaterialName,
    string UnitOfMeasure,
    decimal Quantity);

public sealed record SparePartLineRequest(Guid MaterialId, decimal Quantity);

public sealed record MaintenancePlanSummaryDto(
    Guid Id,
    string Code,
    string Name,
    MaintenanceTargetDto Target,
    MaintenanceType Type,
    MaintenanceTrigger Trigger,
    int? IntervalDays,
    decimal? UsageInterval,
    string? UsageUnit,
    DateOnly? LastPerformedOn,
    DateOnly? NextDueOn,
    decimal? UsageRemaining,
    bool IsDue,
    bool IsOverdue,
    bool IsActive,
    string? OpenWorkOrderNumber);

public sealed record MaintenancePlanDetailDto(
    MaintenancePlanSummaryDto Plan,
    string? Description,
    int LeadDays,
    MaintenancePriority Priority,
    int EstimatedMinutes,
    decimal CurrentMeterReading,
    decimal MeterAtLastPerformance,
    DateTimeOffset? MeterReadAtUtc,
    IReadOnlyList<MaintenanceTaskDto> Tasks,
    IReadOnlyList<SparePartLineDto> SpareParts,
    IReadOnlyList<WorkOrderSummaryDto> RecentWorkOrders,
    Guid Version);

public sealed record MaintenancePlanRequest(
    string Code,
    Guid? EquipmentId,
    Guid? ToolId,
    string Name,
    string? Description,
    MaintenanceType Type,
    MaintenanceTrigger Trigger,
    int? IntervalDays,
    decimal? UsageInterval,
    string? UsageUnit,
    int LeadDays,
    MaintenancePriority Priority,
    int EstimatedMinutes,
    DateOnly? FirstDueOn,
    IReadOnlyList<MaintenanceTaskRequest>? Tasks,
    IReadOnlyList<SparePartLineRequest>? SpareParts,
    Guid? Version = null);

public sealed record MeterReadingRequest(decimal Reading, bool MeterWasReset);

public sealed record RescheduleRequest(DateOnly NextDueOn);

public sealed record MaintenancePlanFilter(
    Guid? EquipmentId,
    Guid? ToolId,
    MaintenanceType? Type,
    bool DueOnly,
    bool IncludeInactive);

// ---- work orders --------------------------------------------------------------------------------

public sealed record WorkOrderSummaryDto(
    Guid Id,
    string Number,
    MaintenanceType Type,
    MaintenancePriority Priority,
    string Title,
    MaintenanceTargetDto Target,
    MaintenanceWorkOrderStatus Status,
    string? AssignedTechnician,
    DateOnly? DueOn,
    bool IsOverdue,
    DateTimeOffset ReportedAtUtc,
    string ReportedBy,
    DateTimeOffset? CompletedAtUtc,
    decimal? DowntimeMinutes,
    string? PlanCode);

public sealed record WorkOrderTaskDto(
    Guid Id,
    int Sequence,
    string Description,
    bool RequiresMeasurement,
    string? Unit,
    decimal? LowerLimit,
    decimal? UpperLimit,
    bool IsDone,
    decimal? MeasuredValue,
    bool? IsWithinLimits,
    string? Remark,
    DateTimeOffset? DoneAtUtc,
    string? DoneBy);

public sealed record WorkOrderSparePartDto(
    Guid MaterialId,
    string MaterialCode,
    string MaterialName,
    string UnitOfMeasure,
    decimal PlannedQuantity,
    decimal UsedQuantity);

public sealed record LaborEntryDto(
    Guid Id,
    string Technician,
    int Minutes,
    DateOnly WorkedOn,
    string? Note,
    DateTimeOffset RecordedAtUtc);

public sealed record WorkOrderDetailDto(
    WorkOrderSummaryDto WorkOrder,
    string? Description,
    Guid? PlantId,
    Guid? MaintenancePlanId,
    Guid? AndonCallId,
    string? AndonCallNumber,
    DateTimeOffset? AssignedAtUtc,
    DateTimeOffset? FailureStartedAtUtc,
    DateTimeOffset? StartedAtUtc,
    string? HoldReason,
    string? CompletedBy,
    DateTimeOffset? RestoredAtUtc,
    string? FailureCode,
    string? Cause,
    string? Remedy,
    string? CompletionNotes,
    DateTimeOffset? ClosedAtUtc,
    string? ClosedBy,
    string? CancelReason,
    int LaborMinutes,
    bool SparePartsPostStock,
    IReadOnlyList<WorkOrderTaskDto> Tasks,
    IReadOnlyList<WorkOrderSparePartDto> SpareParts,
    IReadOnlyList<LaborEntryDto> Labor,
    Guid Version);

public sealed record WorkOrderFilter(
    MaintenanceWorkOrderStatus? Status,
    MaintenanceType? Type,
    Guid? EquipmentId,
    Guid? ToolId,
    string? AssignedTechnician,
    bool OpenOnly,
    bool OverdueOnly);

/// <summary>
/// Opens a work order. Breakdowns and corrective work may be reported by anyone with maintenance.request; planned
/// types need maintenance.plan. With an Andon call the equipment linked to the call's machine is used when no
/// target is given.
/// </summary>
public sealed record CreateWorkOrderRequest(
    MaintenanceType Type,
    MaintenancePriority Priority,
    string Title,
    string? Description,
    Guid? EquipmentId,
    Guid? ToolId,
    DateOnly? DueOn,
    DateTimeOffset? FailureStartedAtUtc,
    Guid? AndonCallId,
    IReadOnlyList<MaintenanceTaskRequest>? Tasks);

public sealed record UpdateWorkOrderRequest(
    MaintenancePriority Priority,
    string Title,
    string? Description,
    DateOnly? DueOn,
    Guid? Version = null);

public sealed record AssignWorkOrderRequest(string Technician);

public sealed record WorkOrderReasonRequest(string? Reason, string? ReasonCode = null);

public sealed record RecordTaskRequest(decimal? MeasuredValue, string? Remark);

/// <summary>Spare parts taken for the work order. With a storage location the stock is issued (inventory module).</summary>
public sealed record UseSparePartRequest(Guid MaterialId, decimal Quantity, Guid? StorageLocationId, Guid? LotId);

public sealed record PlanSparePartRequest(Guid MaterialId, decimal PlannedQuantity);

public sealed record LaborRequest(int Minutes, DateOnly? WorkedOn, string? Technician, string? Note);

public sealed record CompleteWorkOrderRequest(
    string? FailureCode,
    string? Cause,
    string? Remedy,
    string? Notes,
    DateTimeOffset? RestoredAtUtc,
    decimal? MeterReading);

// ---- calibration --------------------------------------------------------------------------------

public sealed record CalibrationPointDto(
    int Sequence,
    string Description,
    decimal NominalValue,
    decimal Tolerance,
    string? Unit,
    decimal AsFoundValue,
    decimal? AsLeftValue,
    bool IsAsFoundInTolerance,
    bool IsAsLeftInTolerance);

public sealed record CalibrationSummaryDto(
    Guid Id,
    string Number,
    MaintenanceTargetDto Target,
    DateOnly CalibratedOn,
    string PerformedBy,
    string? ExternalLaboratory,
    string? CertificateNumber,
    CalibrationResult Result,
    bool WasFoundOutOfTolerance,
    DateOnly? NextDueOn);

public sealed record CalibrationDetailDto(
    CalibrationSummaryDto Calibration,
    string? ReferenceStandard,
    string? Notes,
    Guid? MaintenanceWorkOrderId,
    string? MaintenanceWorkOrderNumber,
    DateTimeOffset RecordedAtUtc,
    string RecordedBy,
    IReadOnlyList<CalibrationPointDto> Points);

public sealed record CalibrationPointRequest(
    string Description,
    decimal NominalValue,
    decimal Tolerance,
    string? Unit,
    decimal AsFoundValue,
    decimal? AsLeftValue);

public sealed record RecordCalibrationRequest(
    Guid? EquipmentId,
    Guid? ToolId,
    DateOnly CalibratedOn,
    string? PerformedBy,
    string? ExternalLaboratory,
    string? CertificateNumber,
    string? ReferenceStandard,
    string? Notes,
    Guid? MaintenanceWorkOrderId,
    IReadOnlyList<CalibrationPointRequest> Points);

public sealed record CalibrationFilter(Guid? EquipmentId, Guid? ToolId, CalibrationResult? Result);

/// <summary>An equipment item or tool whose calibration is due within the horizon, overdue, or failed.</summary>
public sealed record CalibrationDueDto(
    MaintenanceTargetDto Target,
    int? IntervalDays,
    DateOnly? LastCalibratedOn,
    DateOnly? DueOn,
    int? DaysLeft,
    bool IsOverdue,
    bool LastCalibrationFailed);

public sealed record CalibrationIntervalRequest(int? IntervalDays, DateOnly? FirstDueOn);

/// <summary>A production order made with a device while it may have been out of tolerance.</summary>
public sealed record AffectedOrderDto(
    Guid ProductionOrderId,
    string OrderNumber,
    string Operations,
    decimal Quantity,
    DateTimeOffset FirstUseAtUtc,
    DateTimeOffset LastUseAtUtc);

/// <summary>
/// Impact of a calibration found out of tolerance: production made with the device between its last good
/// calibration and this one.
/// </summary>
public sealed record CalibrationImpactDto(
    Guid CalibrationRecordId,
    string Number,
    bool WasFoundOutOfTolerance,
    DateOnly? LastGoodCalibrationOn,
    DateOnly CalibratedOn,
    string Basis,
    IReadOnlyList<AffectedOrderDto> AffectedOrders);

// ---- tools --------------------------------------------------------------------------------------

public sealed record ManagedToolDto(
    Guid Id,
    string Code,
    string Name,
    string? ToolType,
    string? SerialNumber,
    ToolStatus Status,
    decimal? LifeLimit,
    string? LifeUnit,
    int LifeWarningPercent,
    decimal UsageCount,
    decimal TotalUsageCount,
    decimal? LifeRemaining,
    decimal? LifeUsedPercent,
    bool IsLifeWarning,
    bool IsLifeExhausted,
    int RegrindCount,
    DateTimeOffset? LastUsedAtUtc,
    bool IsTorqueTool,
    decimal? TorqueMinimumNewtonMetres,
    decimal? TorqueMaximumNewtonMetres,
    int? CalibrationIntervalDays,
    DateOnly? LastCalibratedOn,
    bool LastCalibrationFailed,
    DateOnly? CalibrationDueOn,
    Guid? AssignedMachineId,
    string? AssignedMachineCode,
    Guid? AssignedWorkCenterId,
    string? AssignedWorkCenterCode,
    IReadOnlyList<string> UsageProblems,
    Guid Version);

public sealed record ToolFilter(
    string? ToolType,
    Guid? MachineId,
    bool ProblemsOnly,
    bool TorqueToolsOnly,
    bool IncludeRetired);

public sealed record ToolManagementRequest(
    decimal? LifeLimit,
    string? LifeUnit,
    int LifeWarningPercent,
    bool IsTorqueTool,
    decimal? TorqueMinimumNewtonMetres,
    decimal? TorqueMaximumNewtonMetres,
    int? CalibrationIntervalDays,
    Guid? Version = null);

public sealed record ToolAssignmentRequest(Guid? MachineId, Guid? WorkCenterId);

public sealed record ResetToolLifeRequest(bool IsRegrind, string? Note);

public sealed record ToolUsageDto(
    Guid Id,
    decimal Quantity,
    decimal UsageCountAfter,
    Guid? ProductionOrderId,
    string? OrderNumber,
    int? OperationNumber,
    DateTimeOffset RecordedAtUtc,
    string RecordedBy,
    bool IsArchived);

public sealed record ToolHistoryDto(
    ManagedToolDto Tool,
    IReadOnlyList<ToolUsageDto> Usage,
    IReadOnlyList<CalibrationSummaryDto> Calibrations,
    IReadOnlyList<WorkOrderSummaryDto> WorkOrders);

/// <summary>Result of a tool validation scan (for example at an operator station or a tightening controller).</summary>
public sealed record ToolValidationDto(
    Guid ToolId,
    string Code,
    bool CanBeUsed,
    IReadOnlyList<string> Problems,
    bool IsTorqueTool,
    decimal? TorqueMinimumNewtonMetres,
    decimal? TorqueMaximumNewtonMetres);

// ---- equipment, reliability and dashboard -------------------------------------------------------

public sealed record EquipmentMaintenanceDto(
    Guid Id,
    string Code,
    string Name,
    EquipmentClass Class,
    EquipmentStatus Status,
    Guid PlantId,
    Guid? ParentEquipmentId,
    Guid? MachineId,
    DateOnly? CommissionedOn,
    DateOnly? DecommissionedOn,
    int? CalibrationIntervalDays,
    DateOnly? LastCalibratedOn,
    CalibrationResult? LastCalibrationResult,
    DateOnly? CalibrationDueOn,
    int OpenWorkOrderCount,
    int ActivePlanCount);

public sealed record ReliabilityRowDto(
    Guid EquipmentId,
    string EquipmentCode,
    string EquipmentName,
    int FailureCount,
    decimal DowntimeHours,
    decimal? MeanTimeBetweenFailuresHours,
    decimal? MeanTimeToRepairHours,
    decimal AvailabilityPercent);

public sealed record ReliabilityReportDto(
    DateTimeOffset FromUtc,
    DateTimeOffset ToUtc,
    IReadOnlyList<ReliabilityRowDto> Rows);

public sealed record EquipmentHistoryDto(
    EquipmentMaintenanceDto Equipment,
    ReliabilityRowDto Reliability,
    IReadOnlyList<WorkOrderSummaryDto> WorkOrders,
    IReadOnlyList<CalibrationSummaryDto> Calibrations,
    IReadOnlyList<MaintenancePlanSummaryDto> Plans);

public sealed record MaintenanceDashboardDto(
    int OpenWorkOrders,
    int OpenBreakdowns,
    int OverdueWorkOrders,
    int DuePlans,
    int OverduePlans,
    int CalibrationsDueSoon,
    int CalibrationsOverdue,
    int ToolsWithProblems,
    int ToolsNearLifeLimit,
    int EquipmentDown,
    IReadOnlyList<WorkOrderSummaryDto> OpenBreakdownList,
    IReadOnlyList<CalibrationDueDto> CalibrationDueList,
    IReadOnlyList<ReliabilityRowDto> WorstReliability);

public sealed record GenerationResultDto(int WorkOrdersCreated, IReadOnlyList<string> WorkOrderNumbers);
