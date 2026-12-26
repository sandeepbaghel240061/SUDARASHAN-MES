using MES.Domain.Engineering;
using MES.Domain.MasterData;

namespace MES.Engineering;

// ---- BOM ----------------------------------------------------------------------------------------

public sealed record BomSummaryDto(
    Guid Id,
    Guid ProductId,
    string ProductCode,
    string ProductName,
    BomUsage Usage,
    Guid? PlantId,
    string? PlantCode,
    Guid? ProductVariantId,
    string? VariantCode,
    int Alternative,
    string Name,
    bool IsActive,
    string? EffectiveRevision,
    string? OpenRevision,
    RevisionStatus? OpenRevisionStatus);

public sealed record BomDto(
    Guid Id,
    Guid ProductId,
    string ProductCode,
    string ProductName,
    Guid? ProductMaterialId,
    BomUsage Usage,
    Guid? PlantId,
    string? PlantCode,
    Guid? ProductVariantId,
    string? VariantCode,
    int Alternative,
    string Name,
    string? Description,
    decimal BaseQuantity,
    Guid BaseUomId,
    string BaseUomCode,
    decimal YieldPercent,
    bool IsActive,
    Guid? DerivedFromBomId,
    IReadOnlyList<EngineeringRevisionDto> Revisions,
    Guid Version);

/// <summary>Revision header shared by BOMs and routings (<see cref="LineCount"/> = items or operations).</summary>
public sealed record EngineeringRevisionDto(
    Guid Id,
    string RevisionCode,
    string? ChangeDescription,
    RevisionStatus Status,
    DateTimeOffset? EffectiveFrom,
    DateTimeOffset? EffectiveTo,
    string? SubmittedBy,
    DateTimeOffset? SubmittedAtUtc,
    string? ApprovedBy,
    DateTimeOffset? ApprovedAtUtc,
    string? ReviewComment,
    Guid? ChangeOrderId,
    string? ChangeOrderNumber,
    Guid? SourceRevisionId,
    int LineCount,
    string? CreatedBy,
    DateTimeOffset CreatedAtUtc,
    Guid Version);

public sealed record BomItemDto(
    Guid Id,
    int ItemNumber,
    Guid MaterialId,
    string MaterialCode,
    string MaterialName,
    MaterialType MaterialType,
    MaterialStatus MaterialStatus,
    decimal Quantity,
    Guid UomId,
    string UomCode,
    BomItemCategory Category,
    decimal ScrapPercent,
    bool IsFixedQuantity,
    int? OperationNumber,
    string? AlternateGroup,
    int AlternatePriority,
    decimal UsageProbabilityPercent,
    string? ReferenceDesignators,
    string? VariantCondition,
    DateTimeOffset? ValidFrom,
    DateTimeOffset? ValidTo,
    bool IsCritical,
    bool IsBackflushed,
    string? Notes,
    bool HasOwnBom,
    IReadOnlyList<BomSubstituteDto> Substitutes);

public sealed record BomSubstituteDto(
    Guid Id,
    Guid MaterialId,
    string MaterialCode,
    string MaterialName,
    decimal QuantityFactor,
    int Priority,
    string? Reason,
    DateTimeOffset? ValidFrom,
    DateTimeOffset? ValidTo);

public sealed record BomRevisionDetailDto(Guid BomId, EngineeringRevisionDto Revision, IReadOnlyList<BomItemDto> Items);

public sealed record BomRequest(
    Guid ProductId,
    BomUsage Usage,
    Guid? PlantId,
    Guid? ProductVariantId,
    int Alternative,
    string Name,
    string? Description,
    decimal BaseQuantity,
    Guid BaseUomId,
    decimal YieldPercent = 100,
    Guid? Version = null);

public sealed record EngineeringRevisionRequest(
    string RevisionCode,
    string? ChangeDescription,
    DateTimeOffset? EffectiveFrom,
    Guid? CopyFromRevisionId = null);

public sealed record BomItemRequest(
    int? ItemNumber,
    Guid MaterialId,
    decimal Quantity,
    Guid? UomId,
    BomItemCategory Category = BomItemCategory.Stock,
    decimal ScrapPercent = 0,
    bool IsFixedQuantity = false,
    int? OperationNumber = null,
    string? AlternateGroup = null,
    int AlternatePriority = 1,
    decimal UsageProbabilityPercent = 100,
    string? ReferenceDesignators = null,
    string? VariantCondition = null,
    DateTimeOffset? ValidFrom = null,
    DateTimeOffset? ValidTo = null,
    bool IsCritical = false,
    bool IsBackflushed = false,
    string? Notes = null);

public sealed record SubstituteRequest(
    Guid MaterialId,
    decimal QuantityFactor = 1,
    int Priority = 1,
    string? Reason = null,
    DateTimeOffset? ValidFrom = null,
    DateTimeOffset? ValidTo = null);

public sealed record ReorderRequest(IReadOnlyList<Guid> ItemIds);

public sealed record EngineeringReviewRequest(string? Comment);

public sealed record DeriveBomRequest(Guid? PlantId, string? Name, Guid? SourceRevisionId = null);

public sealed record ExplosionRequest(
    decimal Quantity = 1,
    DateTimeOffset? At = null,
    Guid? ProductVariantId = null,
    AlternateMode Alternates = AlternateMode.PrimaryOnly,
    Guid? RevisionId = null);

public sealed record ExplodedLineDto(
    int Level,
    string Path,
    string? ParentPath,
    int ItemNumber,
    Guid MaterialId,
    string MaterialCode,
    string MaterialName,
    decimal Quantity,
    string UomCode,
    BomItemCategory Category,
    decimal ScrapPercent,
    int? OperationNumber,
    string? AlternateGroup,
    bool IsCritical,
    bool HasChildren,
    Guid? ChildBomId,
    string? ChildRevisionCode,
    string? ReferenceDesignators,
    string? Warning);

public sealed record RequirementDto(
    Guid MaterialId,
    string MaterialCode,
    string MaterialName,
    MaterialType MaterialType,
    MaterialStatus MaterialStatus,
    decimal Quantity,
    string UomCode,
    bool IsMadeInHouse,
    int Level,
    bool IsCritical);

public sealed record ExplosionDto(
    Guid BomId,
    string BomName,
    string ProductCode,
    string RevisionCode,
    decimal Quantity,
    string UomCode,
    DateTimeOffset At,
    IReadOnlyList<ExplodedLineDto> Lines,
    IReadOnlyList<RequirementDto> Requirements,
    IReadOnlyList<string> Warnings);

public sealed record IssueDto(IssueSeverity Severity, int? ItemNumber, string Message);

public sealed record BomValidationDto(
    Guid BomId,
    Guid RevisionId,
    string RevisionCode,
    IReadOnlyList<IssueDto> Issues,
    bool CanSubmit,
    string? RoutingCode,
    bool MaterialAvailabilityChecked,
    string Note);

public sealed record DifferenceDto(
    ChangeKind Kind,
    Guid MaterialId,
    string MaterialCode,
    string MaterialName,
    int? OldItemNumber,
    int? NewItemNumber,
    IReadOnlyList<FieldChange> Changes);

public sealed record BomComparisonDto(string LeftLabel, string RightLabel, IReadOnlyList<DifferenceDto> Differences);

public sealed record WhereUsedDto(
    int Level,
    Guid MaterialId,
    string MaterialCode,
    Guid BomId,
    string BomName,
    BomUsage Usage,
    Guid ProductId,
    string ProductCode,
    string ProductName,
    Guid? ProductMaterialId,
    Guid RevisionId,
    string RevisionCode,
    RevisionStatus RevisionStatus,
    int ItemNumber,
    decimal Quantity,
    string UomCode,
    bool AsSubstitute);

public sealed record MaterialOptionDto(
    Guid Id,
    string Code,
    string Name,
    MaterialType Type,
    MaterialStatus Status,
    Guid BaseUomId,
    string BaseUomCode);

// ---- Routing ------------------------------------------------------------------------------------

public sealed record RoutingSummaryDto(
    Guid Id,
    string Code,
    string Name,
    Guid ProductId,
    string ProductCode,
    RoutingType Type,
    int Alternative,
    string? PlantCode,
    string? LineCode,
    string? WorkCenterCode,
    string? VariantCode,
    bool IsActive,
    string? EffectiveRevision,
    string? OpenRevision,
    RevisionStatus? OpenRevisionStatus);

public sealed record RoutingDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    Guid ProductId,
    string ProductCode,
    string ProductName,
    RoutingType Type,
    int Alternative,
    Guid? PlantId,
    Guid? ProductionLineId,
    Guid? WorkCenterId,
    Guid? ProductVariantId,
    decimal? MinLotSize,
    decimal? MaxLotSize,
    bool IsActive,
    IReadOnlyList<EngineeringRevisionDto> Revisions,
    Guid Version);

public sealed record RoutingRequest(
    string Code,
    Guid ProductId,
    RoutingType Type,
    int Alternative,
    string Name,
    string? Description,
    Guid? PlantId = null,
    Guid? ProductionLineId = null,
    Guid? WorkCenterId = null,
    Guid? ProductVariantId = null,
    decimal? MinLotSize = null,
    decimal? MaxLotSize = null,
    Guid? Version = null);

public sealed record RoutingOperationRequest(
    int? OperationNumber,
    string? Name,
    OperationType? Type,
    Guid? OperationDefinitionId = null,
    string? Description = null,
    Guid? WorkCenterId = null,
    Guid? MachineId = null,
    Guid? ResourceId = null,
    decimal? SetupTimeSeconds = null,
    decimal? CycleTimeSeconds = null,
    decimal TeardownTimeSeconds = 0,
    decimal BaseQuantity = 1,
    decimal? TaktTimeSeconds = null,
    decimal LaborCount = 1,
    string? SkillCode = null,
    bool IsReportingPoint = true,
    string? WorkInstructions = null,
    string? DocumentCode = null);

public sealed record OperationToolDto(
    Guid Id,
    Guid? ToolId,
    string? ToolCode,
    string? ToolType,
    decimal Quantity,
    string? Notes);
public sealed record ToolRequirementRequest(Guid? ToolId, string? ToolType, decimal Quantity = 1, string? Notes = null);

public sealed record CheckpointDto(
    Guid Id,
    int Sequence,
    string Characteristic,
    CheckpointType Type,
    decimal? NominalValue,
    decimal? LowerLimit,
    decimal? UpperLimit,
    Guid? UomId,
    string? UomCode,
    string? SamplingRule,
    bool IsMandatory,
    bool BlocksCompletion,
    string? Instructions);
public sealed record CheckpointRequest(
    int? Sequence,
    string Characteristic,
    CheckpointType Type,
    decimal? NominalValue = null,
    decimal? LowerLimit = null,
    decimal? UpperLimit = null,
    Guid? UomId = null,
    string? SamplingRule = null,
    bool IsMandatory = true,
    bool BlocksCompletion = true,
    string? Instructions = null);

public sealed record OperationMaterialDto(
    int ItemNumber,
    Guid MaterialId,
    string MaterialCode,
    string MaterialName,
    decimal Quantity,
    string UomCode,
    bool IsCritical,
    bool IsBackflushed);

public sealed record RoutingOperationDto(
    Guid Id,
    int OperationNumber,
    string Name,
    string? Description,
    OperationType Type,
    Guid? OperationDefinitionId,
    string? OperationDefinitionCode,
    Guid? WorkCenterId,
    string? WorkCenterCode,
    Guid? MachineId,
    string? MachineCode,
    Guid? ResourceId,
    string? ResourceCode,
    decimal SetupTimeSeconds,
    decimal CycleTimeSeconds,
    decimal TeardownTimeSeconds,
    decimal BaseQuantity,
    decimal? TaktTimeSeconds,
    decimal LaborCount,
    string? SkillCode,
    bool IsReportingPoint,
    string? WorkInstructions,
    IReadOnlyList<int> Predecessors,
    IReadOnlyList<OperationToolDto> Tools,
    IReadOnlyList<CheckpointDto> Checkpoints,
    IReadOnlyList<OperationMaterialDto> Materials,
    string? DocumentCode = null);

public sealed record OperationLinkDto(Guid Id, int PredecessorNumber, int SuccessorNumber);

public sealed record RoutingRevisionDetailDto(
    Guid RoutingId,
    EngineeringRevisionDto Revision,
    IReadOnlyList<RoutingOperationDto> Operations,
    IReadOnlyList<OperationLinkDto> Links,
    IReadOnlyList<IssueDto> Issues,
    string? MaterialSourceBom,
    IReadOnlyList<OperationMaterialDto> UnmappedMaterials);

public sealed record LinkRequest(int PredecessorNumber, int SuccessorNumber);

public sealed record RoutingScheduleDto(
    Guid RoutingId,
    Guid RevisionId,
    decimal Quantity,
    decimal LeadTimeSeconds,
    decimal TotalWorkSeconds,
    decimal LaborSeconds,
    decimal? BottleneckCycleSecondsPerUnit,
    int? BottleneckOperation,
    IReadOnlyList<ScheduledOperation> Operations);

public sealed record RoutingSelectionRequest(
    Guid ProductId,
    DateTimeOffset? At = null,
    Guid? PlantId = null,
    Guid? ProductionLineId = null,
    Guid? WorkCenterId = null,
    Guid? ProductVariantId = null,
    decimal? Quantity = null,
    RoutingType? Type = null);

public sealed record RoutingSelectionDto(
    Guid? RoutingId,
    string? RoutingCode,
    Guid? RevisionId,
    string? RevisionCode,
    string Explanation,
    IReadOnlyList<RoutingCandidateDto> Candidates);

public sealed record RoutingCandidateDto(
    Guid RoutingId,
    string Code,
    RoutingType Type,
    int Alternative,
    string RevisionCode,
    int Score);

// ---- Change orders ------------------------------------------------------------------------------

public sealed record ChangeOrderSummaryDto(
    Guid Id,
    string Number,
    string Title,
    ChangeReason Reason,
    ChangePriority Priority,
    ChangeOrderStatus Status,
    string RequestedBy,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? PlannedEffectiveDate,
    int ItemCount,
    string? CurrentStep,
    string? NoticeNumber);

public sealed record ChangeOrderDto(
    Guid Id,
    string Number,
    string Title,
    string? Description,
    ChangeReason Reason,
    ChangePriority Priority,
    ChangeOrderStatus Status,
    string RequestedBy,
    DateTimeOffset? PlannedEffectiveDate,
    string? ImpactAssessment,
    StockDisposition Disposition,
    string? SubmittedBy,
    DateTimeOffset? SubmittedAtUtc,
    string? ClosedBy,
    DateTimeOffset? ClosedAtUtc,
    string? ClosingComment,
    string? ImplementedBy,
    DateTimeOffset? ImplementedAtUtc,
    DateTimeOffset? EffectiveFrom,
    string? NoticeNumber,
    string? NoticeText,
    IReadOnlyList<ChangeOrderItemDto> Items,
    IReadOnlyList<ChangeOrderApprovalDto> Approvals,
    DateTimeOffset CreatedAtUtc,
    Guid Version);

public sealed record ChangeOrderItemDto(
    Guid Id,
    ChangeObjectType ObjectType,
    Guid ObjectId,
    Guid RevisionId,
    string Label,
    string? Description,
    RevisionStatus? RevisionStatus);

public sealed record ChangeOrderApprovalDto(
    Guid Id,
    int Sequence,
    string StepName,
    ApprovalDecision Decision,
    string? DecidedBy,
    DateTimeOffset? DecidedAtUtc,
    string? Comment);

public sealed record ChangeOrderRequest(
    string Title,
    string? Description,
    ChangeReason Reason,
    ChangePriority Priority,
    DateTimeOffset? PlannedEffectiveDate = null,
    string? ImpactAssessment = null,
    StockDisposition Disposition = StockDisposition.NotApplicable,
    Guid? Version = null);

public sealed record ChangeOrderItemRequest(
    ChangeObjectType ObjectType,
    Guid ObjectId,
    Guid RevisionId,
    string? Description = null);

public sealed record ApprovalStepRequest(string StepName);

public sealed record DecisionRequest(string? Comment);

public sealed record ImplementRequest(string? NoticeText);

public sealed record AffectedRevisionDto(
    ChangeObjectType ObjectType,
    Guid ObjectId,
    Guid RevisionId,
    string Label,
    RevisionStatus Status);

// ---- Equipment and resources ---------------------------------------------------------------------

public sealed record EquipmentDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    EquipmentClass Class,
    Guid PlantId,
    string? PlantCode,
    Guid? ParentEquipmentId,
    string? ParentCode,
    Guid? WorkCenterId,
    string? WorkCenterCode,
    Guid? MachineId,
    string? MachineCode,
    string? Manufacturer,
    string? Model,
    string? SerialNumber,
    string? AssetNumber,
    DateOnly? CommissionedOn,
    EquipmentStatus Status,
    IReadOnlyList<EquipmentPropertyDto> Properties,
    Guid Version);

public sealed record EquipmentPropertyDto(string Name, string Value, string? Unit);

public sealed record EquipmentRequest(
    string Code,
    string Name,
    string? Description,
    EquipmentClass Class,
    Guid PlantId,
    Guid? ParentEquipmentId = null,
    Guid? WorkCenterId = null,
    Guid? MachineId = null,
    string? Manufacturer = null,
    string? Model = null,
    string? SerialNumber = null,
    string? AssetNumber = null,
    DateOnly? CommissionedOn = null,
    IReadOnlyList<EquipmentPropertyDto>? Properties = null,
    Guid? Version = null);

public sealed record ResourceDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    ResourceType Type,
    Guid PlantId,
    string? PlantCode,
    Guid? WorkCenterId,
    string? WorkCenterCode,
    Guid? EquipmentId,
    string? EquipmentCode,
    int Units,
    decimal HoursPerDay,
    decimal EfficiencyPercent,
    decimal CapacityHoursPerDay,
    decimal? CostRatePerHour,
    string? CurrencyCode,
    bool IsActive,
    Guid Version);

public sealed record ResourceRequest(
    string Code,
    string Name,
    string? Description,
    ResourceType Type,
    Guid PlantId,
    Guid? WorkCenterId = null,
    Guid? EquipmentId = null,
    int Units = 1,
    decimal HoursPerDay = 8,
    decimal EfficiencyPercent = 100,
    decimal? CostRatePerHour = null,
    string? CurrencyCode = null,
    Guid? Version = null);

public sealed record LookupDto(Guid Id, string Code, string Name);
