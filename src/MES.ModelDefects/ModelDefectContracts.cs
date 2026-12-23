using MES.Domain.ModelDefects;
using MES.Domain.Quality;

namespace MES.ModelDefects;

// ---- component mapping ----------------------------------------------------------------------------

public sealed record ComponentMappingRequest(
    string PartName,
    ComponentTargetKind TargetKind,
    string TargetCode,
    string? Notes);

public sealed record ComponentMappingDto(
    Guid Id,
    string PartName,
    ComponentTargetKind TargetKind,
    string TargetCode,
    string? TargetName,
    ComponentMappingSource Source,
    string? Notes);

/// <summary>A proposal of the name matcher: this part looks like this item. Nothing is saved until a person accepts it.</summary>
public sealed record ComponentSuggestionDto(
    string PartName,
    ComponentTargetKind TargetKind,
    string TargetCode,
    string TargetName,
    double Score);

public sealed record ComponentMappingOverviewDto(
    Guid Model3DId,
    string ModelCode,
    IReadOnlyList<string> PartNames,
    IReadOnlyList<ComponentMappingDto> Mappings,
    IReadOnlyList<string> UnmappedParts);

public sealed record AcceptSuggestionsRequest(IReadOnlyList<ComponentMappingRequest> Suggestions);

// ---- defects --------------------------------------------------------------------------------------

public sealed record RecordModelDefectRequest(
    Guid Model3DId,
    string PartName,
    string? MarkerPosition,
    Guid DefectCodeId,
    string? ReasonCode,
    DefectSeverity? Severity,
    decimal Quantity,
    string? Notes,
    DateTimeOffset? OccurredAtUtc,
    Guid? ProductionOrderId,
    Guid? MaterialLotId,
    Guid? SerialUnitId,
    Guid? InspectionLotId,
    bool RaiseNonconformance = false,
    string? ProductionOrderNumber = null,
    string? MaterialLotNumber = null,
    string? SerialNumber = null);

public sealed record ModelDefectDto(
    Guid Id,
    string Number,
    Guid Model3DId,
    string ModelCode,
    string PartName,
    string? MarkerPosition,
    string DefectTypeCode,
    string? ReasonCode,
    DefectSeverity Severity,
    decimal Quantity,
    string? Notes,
    DateTimeOffset OccurredAtUtc,
    ModelDefectStatus Status,
    string ReportedBy,
    ComponentTargetKind? ComponentKind,
    string? ComponentCode,
    string? ProductionOrderNumber,
    string? LotNumber,
    string? SerialNumber,
    Guid? InspectionLotId,
    Guid? NonconformanceId,
    string? NonconformanceNumber,
    bool HasPhoto,
    string? ResolutionComment);

public sealed record ModelDefectFilter(
    Guid? Model3DId = null,
    string? PartName = null,
    DateTimeOffset? From = null,
    DateTimeOffset? To = null,
    string? ProductionOrderNumber = null,
    string? LotNumber = null,
    string? SerialNumber = null,
    ModelDefectStatus? Status = null,
    DefectSeverity? Severity = null);

public sealed record ResolveModelDefectRequest(string Comment);

public sealed record ModelDefectPhotoDto(string ContentType, byte[] Content);

// ---- analysis -------------------------------------------------------------------------------------

/// <summary>What the heat-map colours the parts by.</summary>
public enum HeatMapMetric
{
    /// <summary>Number of defects recorded on the part.</summary>
    DefectCount = 1,

    /// <summary>Sum of the quantities of the defects (pieces affected).</summary>
    Quantity = 2,

    /// <summary>Defects weighted by severity: critical 10, major 3, minor 1.</summary>
    SeverityScore = 3,
}

public sealed record HeatMapPartDto(
    string PartName,
    int DefectCount,
    decimal Quantity,
    int SeverityScore,
    DefectSeverity? WorstSeverity,
    double Intensity,
    string ColourHex,
    string? ComponentCode);

public sealed record ModelHeatMapDto(
    Guid Model3DId,
    HeatMapMetric Metric,
    int TotalDefects,
    IReadOnlyList<HeatMapPartDto> Parts);

/// <summary>What the Pareto chart groups the defects by.</summary>
public enum ParetoGrouping
{
    Component = 1,
    DefectType = 2,
    Reason = 3,
}

public sealed record ParetoItemDto(
    string Label,
    int DefectCount,
    decimal Quantity,
    double Percent,
    double CumulativePercent);

/// <summary>A defect type or reason offered when recording a defect.</summary>
public sealed record DefectChoiceDto(Guid? Id, string Code, string Name, string? Category, DefectSeverity? DefaultSeverity);

public sealed record DefectChoicesDto(
    IReadOnlyList<DefectChoiceDto> DefectTypes,
    IReadOnlyList<DefectChoiceDto> Reasons);

public sealed record ModelDefectSummaryDto(
    Guid Model3DId,
    string ModelCode,
    string ModelName,
    int OpenDefects,
    int TotalDefects,
    int MappedParts,
    int PartCount);
