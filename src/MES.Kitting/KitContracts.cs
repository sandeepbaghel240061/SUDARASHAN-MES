using MES.Domain.Kitting;

namespace MES.Kitting;

public sealed record CreateKitRequest(string ProductionOrderNumber, string? StagingArea, DateTimeOffset? RequiredByUtc);

public sealed record PickKitLineRequest(decimal Quantity, Guid StorageLocationId, Guid? LotId);

public sealed record CancelKitRequest(string Reason);

public sealed record KitFilter(KitStatus? Status, string? ProductionOrderNumber);

public sealed record KitLineDto(
    Guid Id,
    Guid ComponentId,
    int ItemNumber,
    string MaterialCode,
    string MaterialName,
    decimal RequiredQuantity,
    decimal PickedQuantity,
    decimal RemainingQuantity,
    string UomCode,
    bool IsLotControlled,
    string? LotNumber,
    Guid? FromStorageLocationId,
    decimal ShortQuantityAtCreation,
    bool IsBackflushed);

public sealed record KitDto(
    Guid Id,
    string Number,
    KitStatus Status,
    Guid ProductionOrderId,
    string ProductionOrderNumber,
    string? StagingArea,
    DateTimeOffset? RequiredByUtc,
    DateTimeOffset? IssuedAtUtc,
    string? CancelReason,
    decimal PercentPicked,
    IReadOnlyList<KitLineDto> Lines);
