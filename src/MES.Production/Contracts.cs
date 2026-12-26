using MES.Domain.Engineering;
using MES.Domain.MasterData;
using MES.Domain.Production;

namespace MES.Production;

// ---- Orders -------------------------------------------------------------------------------------

public sealed record OrderSummaryDto(
    Guid Id,
    string Number,
    OrderType Type,
    ManufacturingMode Mode,
    OrderStatus Status,
    Guid ProductId,
    string ProductCode,
    string ProductName,
    string? PlantCode,
    string? LineCode,
    decimal Quantity,
    decimal GoodQuantity,
    decimal ScrapQuantity,
    string UomCode,
    int Priority,
    DateTimeOffset? PlannedStart,
    DateTimeOffset? DueDate,
    DateTimeOffset? ScheduledStart,
    DateTimeOffset? ScheduledEnd,
    string? BatchNumber,
    decimal ProgressPercent,
    bool IsLate,
    string? CurrentOperation,
    OrderSource Source = OrderSource.Mes);

public sealed record OrderDto(
    Guid Id,
    string Number,
    OrderType Type,
    ManufacturingMode Mode,
    OrderStatus Status,
    string? StatusReason,
    Guid ProductId,
    string ProductCode,
    string ProductName,
    Guid? ProductVariantId,
    string? VariantCode,
    Guid PlantId,
    string PlantCode,
    Guid? ProductionLineId,
    string? LineCode,
    Guid? BomId,
    Guid? BomRevisionId,
    string? BomLabel,
    Guid RoutingId,
    Guid RoutingRevisionId,
    string RoutingLabel,
    decimal Quantity,
    Guid UomId,
    string UomCode,
    int Priority,
    DateTimeOffset? PlannedStart,
    DateTimeOffset? DueDate,
    DateTimeOffset? ScheduledStart,
    DateTimeOffset? ScheduledEnd,
    DateTimeOffset? ActualStart,
    DateTimeOffset? ActualEnd,
    string? BatchNumber,
    Guid? CustomerId,
    string? CustomerCode,
    string? ExternalReference,
    decimal OverDeliveryTolerancePercent,
    string? Notes,
    Guid? ParentOrderId,
    string? ParentOrderNumber,
    Guid? MergedIntoOrderId,
    string? MergedIntoOrderNumber,
    Guid? ReworkOfOrderId,
    string? ReworkOfOrderNumber,
    decimal GoodQuantity,
    decimal ScrapQuantity,
    decimal ReworkQuantity,
    decimal ReworkOpenQuantity,
    decimal OpenQuantity,
    decimal ProgressPercent,
    IReadOnlyList<OrderOperationDto> Operations,
    IReadOnlyList<OrderComponentDto> Components,
    IReadOnlyList<ConfirmationDto> Confirmations,
    IReadOnlyList<OrderEventDto> History,
    IReadOnlyList<RelatedOrderDto> RelatedOrders,
    DateTimeOffset CreatedAtUtc,
    string? CreatedBy,
    Guid Version,
    OrderSource Source = OrderSource.Mes);

public sealed record RelatedOrderDto(Guid Id, string Number, string Relation, OrderStatus Status, decimal Quantity);

public sealed record OrderOperationDto(
    Guid Id,
    int OperationNumber,
    string Name,
    string? Description,
    OperationType Type,
    OperationStatus Status,
    IReadOnlyList<int> Predecessors,
    Guid? WorkCenterId,
    string? WorkCenterCode,
    Guid? MachineId,
    string? MachineCode,
    Guid? AssignedMachineId,
    string? AssignedMachineCode,
    Guid? AssignedOperatorId,
    string? AssignedOperatorName,
    int? DispatchSequence,
    decimal SetupTimeSeconds,
    decimal CycleTimeSeconds,
    decimal BaseQuantity,
    decimal PlannedDurationSeconds,
    decimal LaborCount,
    string? SkillCode,
    bool IsReportingPoint,
    string? WorkInstructions,
    decimal InputQuantity,
    decimal GoodQuantity,
    decimal ScrapQuantity,
    decimal ReworkQuantity,
    decimal WipQuantity,
    DateTimeOffset? ScheduledStart,
    DateTimeOffset? ScheduledEnd,
    DateTimeOffset? ActualStart,
    DateTimeOffset? ActualEnd,
    string? DocumentCode = null);

public sealed record OrderComponentDto(
    Guid Id,
    int ItemNumber,
    Guid MaterialId,
    string MaterialCode,
    string MaterialName,
    BomItemCategory Category,
    decimal RequiredQuantity,
    decimal ConsumedQuantity,
    decimal OpenQuantity,
    string UomCode,
    int OperationNumber,
    bool IsBackflushed,
    bool IsCritical);

public sealed record ConfirmationDto(
    Guid Id,
    Guid OrderId,
    string OrderNumber,
    int OperationNumber,
    string? OperationName,
    string? WorkCenterCode,
    decimal GoodQuantity,
    decimal ScrapQuantity,
    decimal ReworkQuantity,
    string? ScrapReason,
    string? OperatorName,
    string? MachineCode,
    decimal? LaborMinutes,
    bool IsFinal,
    string? Comment,
    string ConfirmedBy,
    DateTimeOffset ConfirmedAtUtc,
    Guid? ReversalOfId,
    bool IsReversed,
    string? ProductCode);

public sealed record OrderEventDto(
    OrderEventKind Kind,
    DateTimeOffset OccurredAtUtc,
    string Actor,
    string Message,
    int? OperationNumber);

/// <summary>New order. Routing and BOM are selected automatically when not given (released revision effective at the planned start).</summary>
public sealed record CreateOrderRequest(
    Guid ProductId,
    Guid PlantId,
    decimal Quantity,
    ManufacturingMode Mode = ManufacturingMode.Discrete,
    Guid? ProductVariantId = null,
    Guid? ProductionLineId = null,
    Guid? RoutingId = null,
    Guid? BomId = null,
    Guid? UomId = null,
    int Priority = 5,
    DateTimeOffset? PlannedStart = null,
    DateTimeOffset? DueDate = null,
    string? BatchNumber = null,
    Guid? CustomerId = null,
    string? ExternalReference = null,
    decimal OverDeliveryTolerancePercent = 0,
    string? Notes = null,
    bool Release = false,
    OrderSource Source = OrderSource.Mes);

public sealed record PlanningRequest(
    int Priority,
    DateTimeOffset? PlannedStart,
    DateTimeOffset? DueDate,
    Guid? ProductionLineId,
    string? BatchNumber,
    decimal OverDeliveryTolerancePercent = 0,
    string? Notes = null,
    Guid? Version = null);

public sealed record QuantityRequest(decimal Quantity);
public sealed record MergeRequest(IReadOnlyList<Guid> SourceOrderIds);
public sealed record CompleteOrderRequest(string? ShortCloseReason, string? ReasonCode = null);
public sealed record ReasonBody(string? Reason, string? ReasonCode = null);
public sealed record ReworkOrderRequest(decimal Quantity, Guid? RoutingId = null, int? Priority = null);

public sealed record OrderListFilter(
    OrderStatus? Status = null,
    Guid? PlantId = null,
    Guid? ProductId = null,
    bool OpenOnly = false,
    Guid? LineId = null,
    int? MostUrgentPriority = null,
    DateTimeOffset? DueFrom = null,
    DateTimeOffset? DueTo = null,
    bool OverdueOnly = false,
    bool IncludeArchived = false,
    OrderSource? Source = null);

/// <summary>What would be used for a new order: routing and BOM revisions selected for the product, plant, variant, quantity and date.</summary>
public sealed record OrderSourceDto(
    Guid? RoutingId,
    string? RoutingLabel,
    Guid? BomId,
    string? BomLabel,
    string Explanation,
    Guid ProductBaseUomId,
    string ProductBaseUomCode,
    IReadOnlyList<LookupItem> Routings,
    IReadOnlyList<LookupItem> Boms);

public sealed record LookupItem(Guid Id, string Code, string Name);

// ---- Shop floor ---------------------------------------------------------------------------------

public sealed record DispatchItemDto(
    Guid OrderId,
    string OrderNumber,
    OrderStatus OrderStatus,
    int Priority,
    Guid ProductId,
    string ProductCode,
    string ProductName,
    string? BatchNumber,
    DateTimeOffset? DueDate,
    Guid OperationId,
    int OperationNumber,
    string OperationName,
    OperationStatus Status,
    Guid? WorkCenterId,
    string? WorkCenterCode,
    int? DispatchSequence,
    Guid? AssignedMachineId,
    string? AssignedMachineCode,
    Guid? AssignedOperatorId,
    string? AssignedOperatorName,
    decimal OrderQuantity,
    decimal InputQuantity,
    decimal GoodQuantity,
    decimal ScrapQuantity,
    decimal ReworkQuantity,
    decimal WipQuantity,
    string UomCode,
    DateTimeOffset? ScheduledStart,
    DateTimeOffset? ScheduledEnd,
    DateTimeOffset? ActualStart,
    decimal PlannedDurationSeconds,
    string? WorkInstructions,
    bool IsLate,
    ManufacturingMode Mode,
    bool OrderOnHold,
    string? DocumentCode = null);

public sealed record DispatchRequest(Guid? MachineId, Guid? OperatorId, int? Sequence);
public sealed record ResequenceRequest(IReadOnlyList<Guid> OperationIds);
public sealed record StartRequest(Guid? MachineId = null, Guid? OperatorId = null);
public sealed record PauseRequest(string? Reason, string? ReasonCode = null);
public sealed record ConfirmRequest(
    decimal GoodQuantity,
    decimal ScrapQuantity = 0,
    decimal ReworkQuantity = 0,
    string? ScrapReason = null,
    Guid? OperatorId = null,
    Guid? MachineId = null,
    decimal? LaborMinutes = null,
    bool IsFinal = false,
    string? Comment = null,
    string? ScrapReasonCode = null,
    string? ReworkReasonCode = null,
    string? SerialNumber = null);
public sealed record ConsumptionRequest(decimal Quantity);

public sealed record WorkCenterOptionDto(
    Guid Id,
    string Code,
    string Name,
    Guid PlantId,
    string PlantCode,
    string LineCode,
    int CapacityUnits,
    IReadOnlyList<LookupItem> Machines);

public sealed record OperatorOptionDto(Guid Id, string EmployeeNumber, string Name, Guid? PlantId);

// ---- Scheduling ---------------------------------------------------------------------------------

public sealed record ScheduleRequest(
    Guid PlantId,
    SchedulingMode Mode = SchedulingMode.Finite,
    SequencingRule Rule = SequencingRule.Priority,
    bool OptimizeChangeovers = true,
    int HorizonDays = 60,
    bool IncludeCreated = false);

public sealed record ScheduleResultDto(
    SchedulingMode Mode,
    SequencingRule Rule,
    DateTimeOffset GeneratedAtUtc,
    IReadOnlyList<ScheduledOrderDto> Orders,
    IReadOnlyList<ScheduledOperationDto> Operations,
    IReadOnlyList<WorkCenterLoadDto> Loads,
    IReadOnlyList<string> Warnings,
    int SetupsSaved,
    bool Applied);

public sealed record ScheduledOrderDto(
    Guid OrderId,
    string OrderNumber,
    int Sequence,
    string ProductCode,
    int Priority,
    DateTimeOffset Start,
    DateTimeOffset End,
    DateTimeOffset? DueDate,
    double LatenessHours);

public sealed record ScheduledOperationDto(
    Guid OrderId,
    string OrderNumber,
    Guid OperationId,
    int OperationNumber,
    string OperationName,
    string? WorkCenterCode,
    int Unit,
    DateTimeOffset Start,
    DateTimeOffset End,
    decimal WorkHours,
    bool SetupSaved);

public sealed record WorkCenterLoadDto(
    Guid WorkCenterId,
    string WorkCenterCode,
    int Units,
    int Operations,
    decimal WorkHours,
    DateTimeOffset? FirstStart,
    DateTimeOffset? LastEnd,
    decimal UtilizationPercent);

// ---- Monitoring ---------------------------------------------------------------------------------

public sealed record WipDto(
    Guid WorkCenterId,
    string WorkCenterCode,
    string WorkCenterName,
    int QueuedOperations,
    int RunningOperations,
    decimal WipQuantity,
    IReadOnlyList<DispatchItemDto> Items);

public sealed record ProductionOverviewDto(
    int Created,
    int Released,
    int InProgress,
    int OnHold,
    int CompletedToday,
    int LateOrders,
    decimal GoodToday,
    decimal ScrapToday,
    decimal ReworkToday);

public sealed record HistoryFilter(
    DateTimeOffset? From = null,
    DateTimeOffset? To = null,
    Guid? WorkCenterId = null,
    Guid? OrderId = null,
    Guid? ProductId = null);
