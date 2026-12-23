using MES.Domain.Electronics;

namespace MES.Electronics;

// ---- moisture sensitive packages ----------------------------------------------------------------

public sealed record MoistureItemRequest(
    string Code,
    string Name,
    Guid? MaterialId,
    Guid? MaterialLotId,
    MoistureSensitivityLevel Level,
    decimal? LabelFloorLifeHours,
    DateOnly? BagSealedExpiryDate,
    string? StorageLocation);

public sealed record StoreDryRequest(string? StorageLocation);

public sealed record BakeRequest(decimal BakeHours, decimal? TemperatureCelsius);

public sealed record ScrapRequest(string Reason);

public sealed record MoistureItemFilter(MoistureItemStatus? Status = null, bool? OnlyAtRisk = null, decimal AtRiskHours = 8);

public sealed record MoistureItemDto(
    Guid Id,
    string Code,
    string Name,
    Guid? MaterialId,
    string? MaterialCode,
    Guid? MaterialLotId,
    MoistureSensitivityLevel Level,
    MoistureItemStatus Status,
    decimal? FloorLifeHours,
    decimal ExposureHours,
    decimal? RemainingHours,
    DateTimeOffset? ExposureStartedAtUtc,
    DateTimeOffset? ExpiresAtUtc,
    DateOnly? BagSealedExpiryDate,
    string? StorageLocation,
    int BakeCount,
    DateTimeOffset? LastBakedAtUtc,
    bool IsUsable,
    string? ReasonNotUsable,
    Guid Version);

// ---- solder paste -------------------------------------------------------------------------------

public sealed record SolderPasteRequest(
    string Code,
    Guid? MaterialId,
    Guid? MaterialLotId,
    string? SupplierLotNumber,
    DateOnly ExpiryDate,
    decimal? MinimumThawHours,
    decimal? MaximumOutOfRefrigeratorHours,
    decimal? MaximumUseHours,
    string? StorageLocation);

public sealed record OpenJarRequest(string? UsedOn);

public sealed record DiscardRequest(string Reason);

public sealed record SolderPasteFilter(SolderPasteStatus? Status = null);

public sealed record SolderPasteDto(
    Guid Id,
    string Code,
    Guid? MaterialId,
    string? MaterialCode,
    Guid? MaterialLotId,
    string? SupplierLotNumber,
    DateOnly ExpiryDate,
    SolderPasteStatus Status,
    string? StorageLocation,
    decimal MinimumThawHours,
    decimal MaximumOutOfRefrigeratorHours,
    decimal MaximumUseHours,
    DateTimeOffset? ThawStartedAtUtc,
    DateTimeOffset? ReadyAtUtc,
    DateTimeOffset? OpenedAtUtc,
    string? OpenedBy,
    string? UsedOn,
    DateTimeOffset? MustBeUsedBeforeUtc,
    bool IsReadyToOpen,
    bool IsUsable,
    string? ReasonNotUsable,
    string? EndReason,
    Guid Version);

/// <summary>Result of the check made before a package or jar is fed to a line.</summary>
public sealed record UsabilityCheckDto(string Code, bool IsUsable, string? Reason);
