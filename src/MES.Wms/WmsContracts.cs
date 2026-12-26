using MES.Domain.Wms;

namespace MES.Wms;

// ---- receiving ------------------------------------------------------------------------------------

public sealed record DeliveryLineInput(Guid MaterialId, decimal ExpectedQuantity);

public sealed record CreateDeliveryRequest(
    string DeliveryNumber,
    Guid ReceivingLocationId,
    string? SupplierName,
    string? ReferenceNumber,
    DateTimeOffset? ExpectedOnUtc,
    IReadOnlyList<DeliveryLineInput> Lines);

public sealed record DeliveryLineDto(
    Guid Id,
    int LineNumber,
    Guid MaterialId,
    string MaterialCode,
    string MaterialName,
    decimal ExpectedQuantity,
    decimal ReceivedQuantity,
    decimal OpenQuantity,
    string UomCode);

public sealed record DeliveryDto(
    Guid Id,
    string DeliveryNumber,
    InboundDeliveryStatus Status,
    string? SupplierName,
    string? ReferenceNumber,
    DateTimeOffset? ExpectedOnUtc,
    Guid ReceivingLocationId,
    string ReceivingLocationCode,
    IReadOnlyList<DeliveryLineDto> Lines);

public sealed record DeliveryFilter(InboundDeliveryStatus? Status = null);

/// <summary>Receipt of (part of) one delivery line. Lot-controlled materials need a lot number.</summary>
public sealed record ReceiveLineRequest(
    decimal Quantity,
    string? LotNumber = null,
    DateOnly? ExpiresOn = null,
    bool ReleaseOnReceipt = false,
    IReadOnlyList<string>? SerialNumbers = null);

public sealed record ReceiveLineResultDto(DeliveryDto Delivery, WarehouseTaskDto PutawayTask);

// ---- tasks ----------------------------------------------------------------------------------------

public sealed record WarehouseTaskFilter(
    WarehouseTaskType? Type = null,
    WarehouseTaskStatus? Status = null,
    bool OnlyOpen = false,
    string? AssignedTo = null);

public sealed record WarehouseTaskDto(
    Guid Id,
    string TaskNumber,
    WarehouseTaskType Type,
    WarehouseTaskStatus Status,
    Guid MaterialId,
    string MaterialCode,
    string MaterialName,
    Guid? LotId,
    string? LotNumber,
    decimal Quantity,
    string UomCode,
    Guid FromLocationId,
    string FromLocationCode,
    Guid ToLocationId,
    string ToLocationCode,
    int Priority,
    string? SourceReference,
    string? AssignedTo,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    string? CompletedBy);

/// <summary>Completing a task. For putaway the worker may confirm another location than the suggested one.</summary>
public sealed record CompleteTaskRequest(Guid? ActualToLocationId = null, string? Notes = null);

public sealed record CancelTaskRequest(string? Reason);

// ---- picking --------------------------------------------------------------------------------------

public sealed record CreateOrderPickListRequest(Guid ProductionOrderId, Guid? DestinationLocationId = null);

public sealed record PickListDto(
    Guid Id,
    string PickListNumber,
    PickListStatus Status,
    string? OrderNumber,
    Guid DestinationLocationId,
    string DestinationLocationCode,
    decimal ShortQuantity,
    int TaskCount,
    int OpenTaskCount,
    IReadOnlyList<WarehouseTaskDto> Tasks);

// ---- rules ----------------------------------------------------------------------------------------

public sealed record CreatePutawayRuleRequest(Guid MaterialId, Guid StorageLocationId, int Priority = 10);

public sealed record PutawayRuleDto(
    Guid Id,
    Guid MaterialId,
    string MaterialCode,
    string MaterialName,
    Guid StorageLocationId,
    string LocationCode,
    int Priority,
    bool IsActive);

public sealed record CreateReplenishmentRuleRequest(
    Guid MaterialId,
    Guid TargetLocationId,
    decimal MinimumQuantity,
    decimal MaximumQuantity);

public sealed record ReplenishmentRuleDto(
    Guid Id,
    Guid MaterialId,
    string MaterialCode,
    string MaterialName,
    Guid TargetLocationId,
    string TargetLocationCode,
    decimal MinimumQuantity,
    decimal MaximumQuantity,
    decimal QuantityOnHand,
    decimal QuantityOnTheWay,
    bool IsBelowMinimum,
    bool IsActive);

/// <summary>What a replenishment run did for one rule.</summary>
public sealed record ReplenishmentRunLineDto(
    Guid RuleId,
    string MaterialCode,
    string TargetLocationCode,
    decimal QuantityNeeded,
    decimal QuantityPlanned,
    decimal ShortQuantity,
    int TasksCreated);

// ---- counting -------------------------------------------------------------------------------------

public sealed record CreateCountRequest(
    Guid PlantId,
    Guid? WarehouseId,
    Guid? StorageLocationId,
    bool IsBlind = true,
    decimal TolerancePercent = 2);

public sealed record RecordCountRequest(decimal CountedQuantity);

public sealed record AddCountLineRequest(Guid MaterialId, Guid? LotId, Guid StorageLocationId);

public sealed record CountLineDto(
    Guid Id,
    Guid MaterialId,
    string MaterialCode,
    string MaterialName,
    Guid? LotId,
    string? LotNumber,
    Guid StorageLocationId,
    string LocationCode,
    string UomCode,
    decimal? BookQuantity,
    decimal? CountedQuantity,
    decimal? Difference,
    bool ExceedsTolerance,
    int CountAttempts,
    string? CountedBy,
    bool IsPosted);

public sealed record CountSessionSummaryDto(
    Guid Id,
    string SessionNumber,
    CountSessionStatus Status,
    bool IsBlind,
    decimal TolerancePercent,
    int LineCount,
    int CountedLineCount,
    int DifferenceLineCount,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? PostedAtUtc,
    string? PostedBy);

public sealed record CountSessionDto(CountSessionSummaryDto Summary, IReadOnlyList<CountLineDto> Lines);

public sealed record CountPostResultDto(CountSessionSummaryDto Summary, int AdjustmentsPosted);

// ---- overview -------------------------------------------------------------------------------------

public sealed record WmsOverviewDto(
    int OpenDeliveries,
    int OpenPutawayTasks,
    int OpenPickTasks,
    int OpenReplenishmentTasks,
    int CountsInProgress,
    int RulesBelowMinimum);
