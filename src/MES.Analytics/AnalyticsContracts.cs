namespace MES.Analytics;

/// <summary>The measures that can be followed over time (one value per day).</summary>
public static class AnalyticsMetrics
{
    public const string OrdersCompleted = "orders-completed";
    public const string ScrapQuantity = "scrap-quantity";
    public const string Nonconformances = "nonconformances";
    public const string DowntimeMinutes = "downtime-minutes";
    public const string Breakdowns = "breakdowns";
    public const string AndonCalls = "andon-calls";

    public static IReadOnlyList<MetricInfo> All { get; } =
    [
        new(OrdersCompleted, "Orders completed", "orders"),
        new(ScrapQuantity, "Scrap quantity of completed orders", "pieces"),
        new(Nonconformances, "Nonconformances reported", "reports"),
        new(DowntimeMinutes, "Machine downtime", "minutes"),
        new(Breakdowns, "Breakdowns", "failures"),
        new(AndonCalls, "Andon calls", "calls"),
    ];
}

public sealed record MetricInfo(string Key, string Title, string Unit);

public sealed record SeriesPoint(DateOnly Day, double Value);

public sealed record MetricSeriesDto(string Metric, string Title, string Unit, IReadOnlyList<SeriesPoint> Points);

public enum AnalyticsEngine
{
    /// <summary>The Python service when it is configured and reachable, otherwise the built-in methods.</summary>
    Auto = 0,
    BuiltIn = 1,
    Python = 2,
}

public sealed record ForecastDto(
    string Metric,
    string Title,
    string Unit,
    string EngineUsed,
    string? Note,
    IReadOnlyList<SeriesPoint> History,
    IReadOnlyList<ForecastPoint> Forecast);

public sealed record ForecastPoint(DateOnly Day, double Value, double Lower, double Upper);

public sealed record AnomalyDto(
    string Metric,
    string Title,
    string Unit,
    string EngineUsed,
    string? Note,
    double Threshold,
    IReadOnlyList<AnomalyPoint> Points);

public sealed record AnomalyPoint(DateOnly Day, double Value, double Score, bool IsAnomaly);

public sealed record AnalyticsStatusDto(bool PythonConfigured, bool PythonReachable, string? PythonVersion, string? Message);

// ---- KPIs -------------------------------------------------------------------------------------

public sealed record ProductionKpis(
    int OrdersCompleted,
    int OrdersInProgress,
    double? OnTimeDeliveryPercent,
    decimal GoodQuantity,
    decimal ScrapQuantity,
    double? FirstPassYieldPercent);

public sealed record QualityKpis(int NonconformancesReported, int OpenNonconformances, int OpenCriticalNonconformances);

public sealed record MaintenanceKpis(int Breakdowns, double? MeanTimeToRestoreMinutes, int OpenWorkOrders);

public sealed record AndonKpis(int Calls, int OpenCalls, double? AverageMinutesToAcknowledge);

public sealed record MachineKpi(
    Guid MachineId,
    string Code,
    string Name,
    double RunningMinutes,
    double DownMinutes,
    double ObservedMinutes,
    double? AvailabilityPercent,
    double? PerformancePercent = null,
    double? QualityPercent = null,
    double? OeePercent = null);

public sealed record KpiDashboardDto(
    DateTimeOffset FromUtc,
    DateTimeOffset ToUtc,
    ProductionKpis? Production,
    QualityKpis? Quality,
    MaintenanceKpis? Maintenance,
    AndonKpis? Andon,
    IReadOnlyList<MachineKpi>? MachinesByDowntime);

// ---- digital twin -----------------------------------------------------------------------------

public enum TwinHealth
{
    /// <summary>No information (machine offline or never connected).</summary>
    Unknown = 0,
    Ok = 1,
    Warning = 2,
    Critical = 3,
}

public enum TwinNodeKind
{
    Plant = 1,
    Factory = 2,
    Area = 3,
    Line = 4,
    WorkCenter = 5,
    Machine = 6,
}

public sealed record TwinNodeDto(
    Guid Id,
    TwinNodeKind Kind,
    string Code,
    string Name,
    TwinHealth Health,
    string? MachineState,
    DateTimeOffset? StateSinceUtc,
    int OpenAndonCalls,
    int OrdersInProgress,
    IReadOnlyList<TwinNodeDto> Children);

public sealed record DigitalTwinDto(
    DateTimeOffset GeneratedAtUtc,
    int MachineCount,
    int MachinesRunning,
    int MachinesDown,
    int OpenAndonCalls,
    IReadOnlyList<TwinNodeDto> Plants);
