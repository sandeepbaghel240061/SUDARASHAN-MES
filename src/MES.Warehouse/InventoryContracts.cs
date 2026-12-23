using MES.Domain.Inventory;
using MES.Domain.Organization;
using MES.Domain.Production;

namespace MES.Warehouse;

// ---- lookups --------------------------------------------------------------------------------------

public sealed record MaterialOptionDto(
    Guid Id,
    string Code,
    string Name,
    Guid BaseUomId,
    string BaseUomCode,
    bool IsLotControlled,
    bool IsSerialControlled,
    int? ShelfLifeDays);

public sealed record LocationOptionDto(
    Guid Id,
    string Code,
    string Name,
    StorageLocationType Type,
    bool IsBlocked,
    Guid WarehouseId,
    string WarehouseCode,
    WarehouseType WarehouseType,
    Guid PlantId,
    string PlantCode);

// ---- stock ----------------------------------------------------------------------------------------

public sealed record StockFilter(
    Guid? PlantId = null,
    Guid? WarehouseId = null,
    Guid? StorageLocationId = null,
    Guid? MaterialId = null,
    Guid? LotId = null,
    bool UsableOnly = false);

/// <summary>Stock of one material and lot in one location, in the material's base unit.</summary>
public sealed record StockRowDto(
    Guid BalanceId,
    Guid MaterialId,
    string MaterialCode,
    string MaterialName,
    Guid? LotId,
    string? LotNumber,
    LotStatus? LotStatus,
    DateOnly? ExpiresOn,
    Guid StorageLocationId,
    string LocationCode,
    string LocationName,
    StorageLocationType LocationType,
    bool LocationIsBlocked,
    Guid WarehouseId,
    string WarehouseCode,
    Guid PlantId,
    string PlantCode,
    decimal Quantity,
    string UomCode,
    bool IsUsable,
    DateTimeOffset? LastMovementAtUtc);

public sealed record GoodsReceiptRequest(
    Guid MaterialId,
    Guid StorageLocationId,
    decimal Quantity,
    string? LotNumber = null,
    Guid? SupplierId = null,
    string? SupplierLotNumber = null,
    string? Reference = null,
    DateOnly? ManufacturedOn = null,
    DateOnly? ExpiresOn = null,
    bool ReleaseOnReceipt = false,
    IReadOnlyList<string>? SerialNumbers = null,
    string? Notes = null);

public sealed record ReceiptResultDto(
    Guid MovementId,
    Guid? LotId,
    string? LotNumber,
    LotStatus? LotStatus,
    IReadOnlyList<string> SerialNumbers);

public sealed record TransferRequest(
    Guid MaterialId,
    Guid? LotId,
    Guid FromLocationId,
    Guid ToLocationId,
    decimal Quantity,
    IReadOnlyList<Guid>? SerialUnitIds = null,
    string? Reason = null,
    string? Reference = null);

/// <summary>A stock count: the quantity found in the location. The difference is posted as an adjustment.</summary>
public sealed record StockCountRequest(
    Guid MaterialId,
    Guid? LotId,
    Guid StorageLocationId,
    decimal CountedQuantity,
    string? Reason,
    string? Reference = null);

public sealed record ScrapRequest(
    Guid MaterialId,
    Guid? LotId,
    Guid StorageLocationId,
    decimal Quantity,
    string? Reason,
    IReadOnlyList<Guid>? SerialUnitIds = null);

public sealed record MovementFilter(
    Guid? MaterialId = null,
    Guid? LotId = null,
    Guid? SerialUnitId = null,
    Guid? StorageLocationId = null,
    Guid? ProductionOrderId = null,
    DateTimeOffset? FromUtc = null,
    DateTimeOffset? ToUtc = null,
    int MaximumRows = 200);

public sealed record MovementDto(
    Guid Id,
    MovementType Type,
    DateTimeOffset PostedAtUtc,
    string PostedBy,
    Guid MaterialId,
    string MaterialCode,
    string MaterialName,
    Guid? LotId,
    string? LotNumber,
    string? SerialNumber,
    string? FromLocationCode,
    string? ToLocationCode,
    decimal Quantity,
    string UomCode,
    Guid? ProductionOrderId,
    string? OrderNumber,
    int? OperationNumber,
    string? Reason,
    string? Reference,
    bool IsArchived);

// ---- lots and serial numbers ----------------------------------------------------------------------

public sealed record LotFilter(
    Guid? MaterialId = null,
    LotStatus? Status = null,
    bool OnlyWithStock = false,
    int? ExpiringWithinDays = null);

public sealed record LotSummaryDto(
    Guid Id,
    string LotNumber,
    Guid MaterialId,
    string MaterialCode,
    string MaterialName,
    LotOrigin Origin,
    LotStatus Status,
    string? StatusReason,
    DateOnly? ManufacturedOn,
    DateOnly? ExpiresOn,
    string? SupplierName,
    string? SupplierLotNumber,
    Guid? ProductionOrderId,
    string? OrderNumber,
    decimal QuantityOnHand,
    string UomCode,
    DateTimeOffset CreatedFirstAtUtc,
    Guid Version);

public sealed record LotDetailDto(
    LotSummaryDto Lot,
    string? ReceiptReference,
    decimal ReceivedQuantity,
    DateTimeOffset StatusChangedAtUtc,
    string StatusChangedBy,
    string? Notes,
    IReadOnlyList<StockRowDto> Stock,
    IReadOnlyList<SerialDto> SerialNumbers,
    IReadOnlyList<MovementDto> RecentMovements);

public sealed record LotStatusRequest(LotStatus Status, string? Reason, Guid? Version = null, string? ReasonCode = null);

public sealed record LotExpiryRequest(DateOnly? ExpiresOn, string? Reason, Guid? Version = null);

public sealed record SerialFilter(Guid? MaterialId = null, Guid? LotId = null, SerialStatus? Status = null);

public sealed record SerialDto(
    Guid Id,
    string SerialNumber,
    Guid MaterialId,
    string MaterialCode,
    string MaterialName,
    Guid? LotId,
    string? LotNumber,
    SerialStatus Status,
    string? StatusReason,
    Guid? StorageLocationId,
    string? LocationCode,
    Guid? ProducedByOrderId,
    string? ProducedByOrderNumber,
    Guid? ConsumedByOrderId,
    string? ConsumedByOrderNumber,
    DateTimeOffset LastMovedAtUtc);

public sealed record SerialStatusRequest(bool Blocked, string? Reason);

// ---- production order material ------------------------------------------------------------------

public sealed record ConsumedItemDto(
    Guid? LotId,
    string? LotNumber,
    Guid? SerialUnitId,
    string? SerialNumber,
    decimal Quantity,
    string BaseUomCode);

/// <summary>Requirement, consumption and stock availability of one order component.</summary>
public sealed record ComponentMaterialDto(
    Guid ComponentId,
    int ItemNumber,
    int OperationNumber,
    Guid MaterialId,
    string MaterialCode,
    string MaterialName,
    bool IsLotControlled,
    bool IsSerialControlled,
    bool IsBackflushed,
    bool IsCritical,
    decimal RequiredQuantity,
    decimal ConsumedQuantity,
    decimal OpenQuantity,
    string ComponentUomCode,
    decimal OpenQuantityInBaseUnit,
    string BaseUomCode,
    decimal UsableInPlant,
    decimal UsableLineSide,
    decimal ShortQuantity,
    IReadOnlyList<StockRowDto> UsableStock,
    IReadOnlyList<ConsumedItemDto> Consumed);

public sealed record ProducedLotDto(
    Guid LotId,
    string LotNumber,
    LotStatus Status,
    decimal ReceivedQuantity,
    int SerialNumberCount);

public sealed record OrderOutputDto(
    Guid? MaterialId,
    string? MaterialCode,
    bool IsSerialControlled,
    string OrderUomCode,
    decimal GoodQuantity,
    decimal ReceivedQuantity,
    decimal OpenToReceive,
    IReadOnlyList<ProducedLotDto> Lots);

public sealed record OrderMaterialsDto(
    Guid OrderId,
    string OrderNumber,
    OrderStatus OrderStatus,
    Guid PlantId,
    string PlantCode,
    BackflushMode BackflushMode,
    bool IsMaterialAvailable,
    IReadOnlyList<ComponentMaterialDto> Components,
    OrderOutputDto Output);

/// <summary>Material issued to an order component; quantity in the component's unit.</summary>
public sealed record IssueRequest(
    Guid ComponentId,
    decimal Quantity,
    Guid StorageLocationId,
    Guid? LotId = null,
    IReadOnlyList<Guid>? SerialUnitIds = null);

/// <summary>Material given back from an order component; quantity in the component's unit.</summary>
public sealed record ReturnRequest(
    Guid ComponentId,
    decimal Quantity,
    Guid StorageLocationId,
    Guid? LotId = null,
    IReadOnlyList<Guid>? SerialUnitIds = null,
    string? Reason = null);

/// <summary>Production output received into stock; quantity in the order's unit.</summary>
public sealed record OutputReceiptRequest(
    decimal Quantity,
    Guid StorageLocationId,
    string? LotNumber = null,
    DateOnly? ExpiresOn = null,
    bool ReleaseOnReceipt = false,
    IReadOnlyList<string>? SerialNumbers = null);

// ---- housekeeping -------------------------------------------------------------------------------

public sealed record InventoryHousekeepingResult(int LotsExpired, int MovementsArchived);
