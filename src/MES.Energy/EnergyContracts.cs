using MES.Domain.Energy;

namespace MES.Energy;

public sealed record CreateEnergyMeterRequest(string Code, string Name, EnergyType EnergyType, string UomCode, string? EquipmentCode, string? ProductionLineCode);
public sealed record RecordEnergyReadingRequest(decimal ReadingValue, DateTimeOffset? ReadingAtUtc, bool MeterWasReplaced, string? ProductionOrderNumber);
public sealed record SetEmissionFactorRequest(EnergyType EnergyType, string UomCode, decimal KilogramsCo2PerUnit, DateTimeOffset? ValidFromUtc, string? Source);
public sealed record EnergyMeterFilter(EnergyType? EnergyType, bool? IsActive);

public sealed record EnergyMeterDto(
    Guid Id,
    string Code,
    string Name,
    EnergyType EnergyType,
    string UomCode,
    string? EquipmentCode,
    string? ProductionLineCode,
    bool IsActive,
    decimal? LastReadingValue,
    DateTimeOffset? LastReadingAtUtc);

public sealed record EnergyReadingDto(
    Guid Id,
    string MeterCode,
    DateTimeOffset ReadingAtUtc,
    decimal ReadingValue,
    decimal Consumption,
    bool MeterWasReplaced,
    string? ProductionOrderNumber,
    string? RecordedBy);

public sealed record EmissionFactorDto(Guid Id, EnergyType EnergyType, string UomCode, decimal KilogramsCo2PerUnit, DateTimeOffset ValidFromUtc, string? Source);

public sealed record EnergyTypeSummary(EnergyType EnergyType, string UomCode, decimal Consumption, decimal KilogramsCo2, bool EmissionFactorMissing);
public sealed record EnergyOrderSummary(string ProductionOrderNumber, EnergyType EnergyType, string UomCode, decimal Consumption, decimal KilogramsCo2, decimal GoodQuantity, decimal? ConsumptionPerGoodUnit, decimal? KilogramsCo2PerGoodUnit);

public sealed record EnergySummaryDto(
    DateTimeOffset FromUtc,
    DateTimeOffset ToUtc,
    decimal TotalKilogramsCo2,
    IReadOnlyList<EnergyTypeSummary> ByEnergyType,
    IReadOnlyList<EnergyOrderSummary> ByProductionOrder);
