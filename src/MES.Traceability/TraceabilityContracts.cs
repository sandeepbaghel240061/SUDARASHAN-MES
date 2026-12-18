using MES.Domain.Inventory;

namespace MES.Traceability;

public enum TraceNodeKind
{
    /// <summary>A lot (batch) of a material.</summary>
    Lot = 1,
    /// <summary>A serial number.</summary>
    Serial = 2,
    /// <summary>A material consumed without lot or serial number (not traceable further).</summary>
    Material = 3,
    /// <summary>A production order.</summary>
    Order = 4,
}

public enum TraceDirection
{
    /// <summary>What went into the item (towards raw materials and suppliers).</summary>
    Backward = 1,
    /// <summary>Where the item went (towards finished goods).</summary>
    Forward = 2,
}

/// <summary>One node of a genealogy tree.</summary>
public sealed record TraceNodeDto(
    TraceNodeKind Kind,
    Guid Id,
    string Title,
    string? Subtitle,
    string? Status,
    decimal? Quantity,
    string? UomCode,
    IReadOnlyList<TraceNodeDto> Children,
    bool IsRepeated = false,
    bool IsTruncated = false);

/// <summary>A lot, serial number or order found by its number.</summary>
public sealed record TraceSearchResultDto(
    TraceNodeKind Kind,
    Guid Id,
    string Number,
    string MaterialOrProduct,
    string Status);

public sealed record TraceResultDto(
    TraceDirection Direction,
    TraceNodeDto Root,
    int NodeCount,
    bool IsTruncated);

public sealed record RecallOrderDto(Guid OrderId, string OrderNumber, string ProductCode, string Status);

public sealed record RecallLotDto(
    Guid LotId,
    string LotNumber,
    string MaterialCode,
    string MaterialName,
    LotStatus Status,
    decimal QuantityOnHand,
    string UomCode,
    IReadOnlyList<string> Locations);

public sealed record RecallSerialDto(
    Guid SerialUnitId,
    string SerialNumber,
    string MaterialCode,
    SerialStatus Status,
    string? Location,
    string? ConsumedByOrderNumber);

/// <summary>Everything reached forward from a suspect lot or serial number.</summary>
public sealed record RecallDto(
    TraceNodeKind SourceKind,
    Guid SourceId,
    string SourceTitle,
    IReadOnlyList<RecallOrderDto> Orders,
    IReadOnlyList<RecallLotDto> Lots,
    IReadOnlyList<RecallSerialDto> SerialNumbers,
    bool IsTruncated);

public sealed record BlockAffectedRequest(TraceNodeKind Kind, Guid Id, string? Reason);

public sealed record BlockAffectedResultDto(int LotsBlocked, int SerialNumbersBlocked, int AlreadyHeld);

/// <summary>Genealogy of one production order: what it consumed and what it produced.</summary>
public sealed record OrderGenealogyDto(
    Guid OrderId,
    string OrderNumber,
    string ProductCode,
    string Status,
    IReadOnlyList<TraceNodeDto> Consumed,
    IReadOnlyList<TraceNodeDto> Produced);
