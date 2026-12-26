using MES.Domain.Dispensing;

namespace MES.Dispensing;

public sealed record CreateScaleRequest(
    string Code,
    string Name,
    string UnitCode,
    decimal Capacity,
    decimal Resolution,
    int CalibrationIntervalDays,
    string? Location);

public sealed record ScaleDto(
    Guid Id,
    string Code,
    string Name,
    string UnitCode,
    decimal Capacity,
    decimal Resolution,
    int CalibrationIntervalDays,
    DateTimeOffset? LastCalibratedAtUtc,
    DateTimeOffset? CalibrationDueAtUtc,
    bool IsCalibrationCurrent,
    string? Location,
    bool IsActive,
    ScaleConnectionType ConnectionType = ScaleConnectionType.Manual,
    string? ConnectionAddress = null,
    int? ConnectionPort = null,
    int? BaudRate = null,
    ScaleProtocol Protocol = ScaleProtocol.Sics);

public sealed record ScaleConnectionRequest(
    ScaleConnectionType ConnectionType,
    string? Address,
    int? Port,
    int? BaudRate,
    ScaleProtocol Protocol = ScaleProtocol.Sics);

/// <summary>One weighing. When Complete is true the total of all weighings is written into the batch record.</summary>
public sealed record DispenseRequest(
    Guid ScaleId,
    string LotNumber,
    decimal TareWeight,
    decimal GrossWeight,
    bool Complete,
    string? DeviationNote,
    bool ReadGrossFromScale = false);

public enum DispensingProgress
{
    NotStarted = 1,
    Partial = 2,
    WithinTolerance = 3,
    Completed = 4,
}

public sealed record DispensingLineDto(
    Guid BatchIngredientId,
    string MaterialCode,
    decimal PlannedQuantity,
    decimal LowerLimit,
    decimal UpperLimit,
    decimal DispensedQuantity,
    decimal RemainingToTarget,
    int WeighingCount,
    int UnverifiedCount,
    string? LotNumber,
    DispensingProgress Progress);

public sealed record DispensingWorklistDto(
    Guid BatchId,
    string BatchNumber,
    string BatchStatus,
    IReadOnlyList<DispensingLineDto> Lines);

public sealed record DispensingRecordDto(
    Guid Id,
    Guid BatchIngredientId,
    string MaterialCode,
    string ScaleCode,
    string LotNumber,
    decimal TareWeight,
    decimal GrossWeight,
    decimal NetQuantity,
    string WeighedBy,
    DateTimeOffset WeighedAtUtc,
    string? VerifiedBy,
    DateTimeOffset? VerifiedAtUtc);

public sealed record DispenseResultDto(DispensingRecordDto Record, DispensingLineDto Line);
