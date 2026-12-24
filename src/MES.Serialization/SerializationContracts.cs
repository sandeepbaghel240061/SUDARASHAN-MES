using MES.Domain.Serialization;

namespace MES.Serialization;

public sealed record SerialSchemeDto(
    Guid Id,
    Guid MaterialId,
    string MaterialCode,
    string MaterialName,
    bool IsSerialControlled,
    string Pattern,
    int SequenceLength,
    int StartAt,
    SerialResetPolicy ResetPolicy,
    long NextSequence,
    string? PeriodKey,
    bool IsActive,
    string Example);

public sealed record SaveSerialSchemeRequest(string Pattern, int SequenceLength, int StartAt, SerialResetPolicy ResetPolicy, bool IsActive = true);

public sealed record ReserveSerialNumbersRequest(int Count, string? OrderNumber, string? LineCode, string? PlantCode);

public sealed record SerialPreviewDto(IReadOnlyList<string> SerialNumbers);

public sealed record DefectGranularityRuleDto(
    Guid Id,
    DefectGranularityScope Scope,
    Guid ScopeId,
    string ScopeCode,
    DefectGranularity Granularity);

public sealed record SaveDefectGranularityRequest(DefectGranularityScope Scope, Guid ScopeId, DefectGranularity Granularity);
