using MES.Analytics;

namespace MES.API.Endpoints;

/// <summary>Analytics: KPIs, daily series, forecasts, anomaly detection and the digital twin.</summary>
internal static class AnalyticsEndpoints
{
    public static RouteGroupBuilder MapAnalyticsEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/analytics").WithTags("Analytics");

        group.MapGet(
            "/status",
            (IAnalyticsService analyticsService, CancellationToken cancellationToken) => analyticsService.GetStatusAsync(cancellationToken))
            .WithSummary("Whether the optional Python analytics service is configured and reachable.");
        group.MapGet("/metrics", (IAnalyticsService analyticsService) => analyticsService.ListMetrics());
        group.MapGet(
            "/kpis",
            (DateTimeOffset? from, DateTimeOffset? to, IAnalyticsService analyticsService, CancellationToken cancellationToken)
                => analyticsService.GetKpisAsync(from, to, cancellationToken))
            .WithSummary("KPIs of a period (default: the last 30 days). Sections the user may not read are left out.");
        group.MapGet(
            "/series/{metric}",
            (string metric, int? days, IAnalyticsService analyticsService, CancellationToken cancellationToken)
                => analyticsService.GetSeriesAsync(metric, days ?? 30, cancellationToken));
        group.MapGet(
            "/forecast/{metric}",
            (string metric, int? historyDays, int? horizonDays, AnalyticsEngine? engine, IAnalyticsService analyticsService, CancellationToken cancellationToken)
                => analyticsService.ForecastAsync(metric, historyDays ?? 60, horizonDays ?? 7, engine ?? AnalyticsEngine.Auto, cancellationToken))
            .WithSummary("Forecast of a daily series. 'auto' uses the Python service when it is configured, otherwise the built-in Holt method.");
        group.MapGet(
            "/anomalies/{metric}",
            (string metric, int? historyDays, double? threshold, AnalyticsEngine? engine, IAnalyticsService analyticsService, CancellationToken cancellationToken)
                => analyticsService.DetectAnomaliesAsync(metric, historyDays ?? 60, threshold ?? 0, engine ?? AnalyticsEngine.Auto, cancellationToken));
        group.MapGet(
            "/digital-twin",
            (Guid? plantId, IDigitalTwinService twinService, CancellationToken cancellationToken)
                => twinService.GetSnapshotAsync(plantId, cancellationToken))
            .WithSummary("Live picture of plants, lines, work centers and machines with health, open Andon calls and orders in progress.");
        return api;
    }
}
