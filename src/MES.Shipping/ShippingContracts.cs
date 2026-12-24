using MES.Domain.Shipping;

namespace MES.Shipping;

public sealed record CreatePackUnitRequest(PackUnitKind Kind, string? Note);
public sealed record PackSerialRequest(string SerialNumber);
public sealed record PackQuantityRequest(string MaterialCode, decimal Quantity);
public sealed record PackIntoRequest(Guid ParentId);
public sealed record CreateShipmentRequest(string? CustomerCode, string? Carrier, string? Reference);
public sealed record AddShipmentUnitRequest(Guid PackUnitId);
public sealed record ShipRequest(string? TrackingNumber);
public sealed record PackUnitFilter(PackUnitStatus? Status, PackUnitKind? Kind);
public sealed record ShipmentFilter(ShipmentStatus? Status, string? CustomerCode);

public sealed record PackUnitDto(
    Guid Id,
    string Number,
    PackUnitKind Kind,
    PackUnitStatus Status,
    string? Note,
    string? MaterialCode,
    decimal Quantity,
    IReadOnlyList<string> SerialNumbers,
    IReadOnlyList<PackUnitDto> Children,
    int TotalUnits);

public sealed record ShipmentDto(
    Guid Id,
    string Number,
    ShipmentStatus Status,
    string? CustomerCode,
    string? Carrier,
    string? Reference,
    string? TrackingNumber,
    DateTimeOffset? ShippedAtUtc,
    string? ShippedBy,
    int TotalUnits,
    IReadOnlyList<PackUnitDto> PackUnits);

/// <summary>Where a serial number is: its carton, pallet and shipment.</summary>
public sealed record SerialTraceDto(
    string SerialNumber,
    IReadOnlyList<string> PackUnitChain,
    string? ShipmentNumber,
    ShipmentStatus? ShipmentStatus,
    string? CustomerCode,
    DateTimeOffset? ShippedAtUtc);
