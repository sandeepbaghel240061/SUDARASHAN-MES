using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Machines;
using MES.Domain.Maintenance;
using MES.Domain.Production;
using MES.Domain.Quality;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Analytics;

public interface IAnalyticsService
{
    Task<AnalyticsStatusDto> GetStatusAsync(CancellationToken cancellationToken = default);

    IReadOnlyList<MetricInfo> ListMetrics();

    /// <summary>KPIs of a period. A section is left out when the user may not read its subject.</summary>
    Task<KpiDashboardDto> GetKpisAsync(DateTimeOffset? fromUtc, DateTimeOffset? toUtc, CancellationToken cancellationToken = default);

    /// <summary>One value per day for the last <paramref name="days"/> days (zero on days without events).</summary>
    Task<MetricSeriesDto> GetSeriesAsync(string metric, int days, CancellationToken cancellationToken = default);

    Task<ForecastDto> ForecastAsync(
        string metric,
        int historyDays,
        int horizonDays,
        AnalyticsEngine engine,
        CancellationToken cancellationToken = default);

    Task<AnomalyDto> DetectAnomaliesAsync(
        string metric,
        int historyDays,
        double threshold,
        AnalyticsEngine engine,
        CancellationToken cancellationToken = default);
}

/// <summary>KPIs, daily series, forecasts and anomaly detection over the live database.</summary>
internal sealed class AnalyticsService(
    IApplicationDbContext db,
    IAccessGuard guard,
    IClock clock,
    IPythonServiceClient pythonClient) : IAnalyticsService
{
    private const int MinimumHistoryDays = 7;
    private const int MaximumHistoryDays = 365;
    private const int MaximumHorizonDays = 60;

    public async Task<AnalyticsStatusDto> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Analytics.Read, cancellationToken);
        var status = await pythonClient.GetStatusAsync(cancellationToken);
        return new AnalyticsStatusDto(status.IsConfigured, status.IsReachable, status.Version, status.Message);
    }

    public IReadOnlyList<MetricInfo> ListMetrics() => AnalyticsMetrics.All;

    // ---- KPIs ---------------------------------------------------------------------------------

    public async Task<KpiDashboardDto> GetKpisAsync(
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Analytics.Read, cancellationToken);
        var now = clock.UtcNow;
        var to = toUtc ?? now;
        var from = fromUtc ?? to.AddDays(-30);
        if (from >= to)
        {
            throw new ValidationFailedException("from", "The start of the period must be before its end.");
        }
        if ((to - from).TotalDays > 366)
        {
            throw new ValidationFailedException("from", "The period can be at most one year.");
        }

        ProductionKpis? production = null;
        if (await guard.HasAsync(Permissions.Production.Read, cancellationToken))
        {
            production = await BuildProductionKpisAsync(from, to, cancellationToken);
        }
        QualityKpis? quality = null;
        if (await guard.HasAsync(Permissions.Quality.Read, cancellationToken))
        {
            quality = await BuildQualityKpisAsync(from, to, cancellationToken);
        }
        MaintenanceKpis? maintenance = null;
        if (await guard.HasAsync(Permissions.Maintenance.Read, cancellationToken))
        {
            maintenance = await BuildMaintenanceKpisAsync(from, to, cancellationToken);
        }
        AndonKpis? andon = null;
        if (await guard.HasAsync(Permissions.Andon.Read, cancellationToken))
        {
            andon = await BuildAndonKpisAsync(from, to, cancellationToken);
        }
        IReadOnlyList<MachineKpi>? machines = null;
        if (await guard.HasAsync(Permissions.Machines.Read, cancellationToken))
        {
            machines = await BuildMachineKpisAsync(from, to, now, cancellationToken);
        }
        return new KpiDashboardDto(from, to, production, quality, maintenance, andon, machines);
    }

    private async Task<ProductionKpis> BuildProductionKpisAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var completedOrders = await db.ProductionOrders.AsNoTracking()
            .Where(order => order.ActualEnd != null && order.ActualEnd >= from && order.ActualEnd <= to
                && (order.Status == OrderStatus.Completed || order.Status == OrderStatus.Closed))
            .Select(order => new { order.ActualEnd, order.DueDate, order.GoodQuantity, order.ScrapQuantity })
            .ToListAsync(cancellationToken);
        var ordersInProgress = await db.ProductionOrders.AsNoTracking()
            .CountAsync(order => order.Status == OrderStatus.InProgress, cancellationToken);

        var ordersWithDueDate = completedOrders.Where(order => order.DueDate != null).ToList();
        double? onTimePercent = null;
        if (ordersWithDueDate.Count > 0)
        {
            var onTimeCount = ordersWithDueDate.Count(order => order.ActualEnd <= order.DueDate);
            onTimePercent = Math.Round(100.0 * onTimeCount / ordersWithDueDate.Count, 1);
        }
        var goodQuantity = completedOrders.Sum(order => order.GoodQuantity);
        var scrapQuantity = completedOrders.Sum(order => order.ScrapQuantity);
        double? firstPassYield = null;
        if (goodQuantity + scrapQuantity > 0)
        {
            firstPassYield = Math.Round((double)(100m * goodQuantity / (goodQuantity + scrapQuantity)), 1);
        }
        return new ProductionKpis(completedOrders.Count, ordersInProgress, onTimePercent, goodQuantity, scrapQuantity, firstPassYield);
    }

    private async Task<QualityKpis> BuildQualityKpisAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var reported = await db.Nonconformances.AsNoTracking()
            .CountAsync(report => report.ReportedAtUtc >= from && report.ReportedAtUtc <= to, cancellationToken);
        var open = await db.Nonconformances.AsNoTracking()
            .CountAsync(report => report.Status == NonconformanceStatus.Open || report.Status == NonconformanceStatus.Dispositioned, cancellationToken);
        var openCritical = await db.Nonconformances.AsNoTracking()
            .CountAsync(
                report => (report.Status == NonconformanceStatus.Open || report.Status == NonconformanceStatus.Dispositioned)
                    && report.Severity == DefectSeverity.Critical,
                cancellationToken);
        return new QualityKpis(reported, open, openCritical);
    }

    private async Task<MaintenanceKpis> BuildMaintenanceKpisAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var breakdowns = await db.MaintenanceWorkOrders.AsNoTracking()
            .Where(workOrder => workOrder.Type == MaintenanceType.Breakdown
                && workOrder.FailureStartedAtUtc != null
                && workOrder.FailureStartedAtUtc >= from && workOrder.FailureStartedAtUtc <= to)
            .Select(workOrder => new { workOrder.FailureStartedAtUtc, workOrder.RestoredAtUtc })
            .ToListAsync(cancellationToken);
        var restored = breakdowns.Where(breakdown => breakdown.RestoredAtUtc != null).ToList();
        double? meanTimeToRestore = null;
        if (restored.Count > 0)
        {
            meanTimeToRestore = Math.Round(
                restored.Average(breakdown => (breakdown.RestoredAtUtc!.Value - breakdown.FailureStartedAtUtc!.Value).TotalMinutes),
                1);
        }
        var openWorkOrders = await db.MaintenanceWorkOrders.AsNoTracking()
            .CountAsync(
                workOrder => workOrder.Status == MaintenanceWorkOrderStatus.Open
                    || workOrder.Status == MaintenanceWorkOrderStatus.Assigned
                    || workOrder.Status == MaintenanceWorkOrderStatus.InProgress
                    || workOrder.Status == MaintenanceWorkOrderStatus.OnHold,
                cancellationToken);
        return new MaintenanceKpis(breakdowns.Count, meanTimeToRestore, openWorkOrders);
    }

    private async Task<AndonKpis> BuildAndonKpisAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var calls = await db.AndonCalls.AsNoTracking()
            .Where(call => call.RaisedAtUtc >= from && call.RaisedAtUtc <= to)
            .Select(call => new { call.RaisedAtUtc, call.AcknowledgedAtUtc })
            .ToListAsync(cancellationToken);
        var openCalls = await db.AndonCalls.AsNoTracking()
            .CountAsync(call => call.Status != AndonStatus.Resolved, cancellationToken);
        var acknowledged = calls.Where(call => call.AcknowledgedAtUtc != null).ToList();
        double? averageMinutes = null;
        if (acknowledged.Count > 0)
        {
            averageMinutes = Math.Round(
                acknowledged.Average(call => (call.AcknowledgedAtUtc!.Value - call.RaisedAtUtc).TotalMinutes),
                1);
        }
        return new AndonKpis(calls.Count, openCalls, averageMinutes);
    }

    private async Task<IReadOnlyList<MachineKpi>> BuildMachineKpisAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var periodEnd = to < now ? to : now;
        var records = await db.MachineStateRecords.AsNoTracking()
            .Where(record => record.StartUtc <= periodEnd && (record.EndUtc == null || record.EndUtc >= from))
            .ToListAsync(cancellationToken);
        var machineIds = records.Select(record => record.MachineId).Distinct().ToList();
        var machines = await db.Machines.AsNoTracking()
            .Where(machine => machineIds.Contains(machine.Id))
            .Select(machine => new { machine.Id, machine.Code, machine.Name })
            .ToDictionaryAsync(machine => machine.Id, cancellationToken);

        // Confirmations booked on each machine in the period give good and scrap counts and the ideal time
        // (standard cycle time of the operation × quantity), which are what performance and quality need.
        var periodStart = from;
        var confirmationRows = await (
            from productionOrder in db.ProductionOrders.AsNoTracking()
            from confirmation in productionOrder.Confirmations
            from orderOperation in productionOrder.Operations
            where orderOperation.Id == confirmation.OperationId
                && confirmation.MachineId != null
                && machineIds.Contains(confirmation.MachineId.Value)
                && confirmation.ConfirmedAtUtc >= periodStart
                && confirmation.ConfirmedAtUtc <= periodEnd
            select new
            {
                MachineId = confirmation.MachineId!.Value,
                confirmation.GoodQuantity,
                confirmation.ScrapQuantity,
                orderOperation.CycleTimeSeconds,
                orderOperation.BaseQuantity
            })
            .ToListAsync(cancellationToken);
        var confirmationsByMachine = confirmationRows.ToLookup(row => row.MachineId);

        var kpis = new List<MachineKpi>();
        foreach (var machineGroup in records.GroupBy(record => record.MachineId))
        {
            if (!machines.TryGetValue(machineGroup.Key, out var machine))
            {
                continue;
            }
            var runningMinutes = machineGroup
                .Where(record => record.State == MachineState.Running)
                .Sum(record => record.MinutesWithin(from, periodEnd));
            var downMinutes = machineGroup
                .Where(record => record.State == MachineState.Down)
                .Sum(record => record.MinutesWithin(from, periodEnd));
            // Time without a connection tells nothing about the machine, so it is not part of the observed time.
            var observedMinutes = machineGroup
                .Where(record => record.State is not (MachineState.Offline or MachineState.Unknown))
                .Sum(record => record.MinutesWithin(from, periodEnd));
            double? availability = observedMinutes > 0
                ? Math.Round(100.0 * (observedMinutes - downMinutes) / observedMinutes, 1)
                : null;
            double? performancePercent = null;
            double? qualityPercent = null;
            double? oeePercent = null;
            var machineConfirmations = confirmationsByMachine[machine.Id].ToList();
            if (observedMinutes > 0 && machineConfirmations.Count > 0)
            {
                double idealMinutes = 0;
                decimal goodQuantity = 0;
                decimal scrapQuantity = 0;
                foreach (var row in machineConfirmations)
                {
                    goodQuantity += row.GoodQuantity;
                    scrapQuantity += row.ScrapQuantity;
                    if (row.BaseQuantity > 0 && row.CycleTimeSeconds > 0)
                    {
                        var idealSecondsPerPart = (double)(row.CycleTimeSeconds / row.BaseQuantity);
                        idealMinutes += idealSecondsPerPart * (double)(row.GoodQuantity + row.ScrapQuantity) / 60.0;
                    }
                }
                var oee = OverallEquipmentEffectiveness.CalculateFromIdealMinutes(
                    observedMinutes, downMinutes, idealMinutes, goodQuantity, scrapQuantity);
                performancePercent = Math.Round(100.0 * oee.Performance, 1);
                qualityPercent = Math.Round(100.0 * oee.Quality, 1);
                oeePercent = Math.Round(100.0 * oee.Oee, 1);
            }
            kpis.Add(new MachineKpi(
                machine.Id,
                machine.Code,
                machine.Name,
                Math.Round(runningMinutes, 1),
                Math.Round(downMinutes, 1),
                Math.Round(observedMinutes, 1),
                availability,
                performancePercent,
                qualityPercent,
                oeePercent));
        }
        return kpis.OrderByDescending(kpi => kpi.DownMinutes).Take(10).ToList();
    }

    // ---- series -------------------------------------------------------------------------------

    public async Task<MetricSeriesDto> GetSeriesAsync(string metric, int days, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Analytics.Read, cancellationToken);
        var info = await FindMetricAsync(metric, cancellationToken);
        var points = await LoadSeriesAsync(info.Key, ClampDays(days), cancellationToken);
        return new MetricSeriesDto(info.Key, info.Title, info.Unit, points);
    }

    public async Task<ForecastDto> ForecastAsync(
        string metric,
        int historyDays,
        int horizonDays,
        AnalyticsEngine engine,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Analytics.Read, cancellationToken);
        var info = await FindMetricAsync(metric, cancellationToken);
        var horizon = Math.Clamp(horizonDays, 1, MaximumHorizonDays);
        var history = await LoadSeriesAsync(info.Key, ClampDays(historyDays), cancellationToken);
        var values = history.Select(point => point.Value).ToList();

        var (forecast, engineUsed, note) = await ForecastValuesAsync(values, horizon, engine, cancellationToken);
        var lastDay = history[^1].Day;
        var forecastPoints = new List<ForecastPoint>();
        for (var index = 0; index < horizon; index++)
        {
            // A count or an amount cannot be below zero.
            forecastPoints.Add(new ForecastPoint(
                lastDay.AddDays(index + 1),
                Math.Max(0, forecast.Forecast[index]),
                Math.Max(0, forecast.LowerBound[index]),
                Math.Max(0, forecast.UpperBound[index])));
        }
        return new ForecastDto(info.Key, info.Title, info.Unit, engineUsed, note, history, forecastPoints);
    }

    public async Task<AnomalyDto> DetectAnomaliesAsync(
        string metric,
        int historyDays,
        double threshold,
        AnalyticsEngine engine,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Analytics.Read, cancellationToken);
        var info = await FindMetricAsync(metric, cancellationToken);
        var history = await LoadSeriesAsync(info.Key, ClampDays(historyDays), cancellationToken);
        var values = history.Select(point => point.Value).ToList();
        var effectiveThreshold = threshold > 0 ? threshold : TimeSeriesMath.DefaultAnomalyThreshold;

        IReadOnlyList<int> anomalyIndexes;
        IReadOnlyList<double> scores;
        string engineUsed;
        string? note = null;
        if (ShouldTryPython(engine))
        {
            try
            {
                var pythonResult = await pythonClient.DetectAnomaliesAsync(values, effectiveThreshold, cancellationToken);
                anomalyIndexes = pythonResult.AnomalyIndexes;
                scores = pythonResult.Scores;
                engineUsed = "python";
                return BuildAnomalyDto(info, engineUsed, note, effectiveThreshold, history, anomalyIndexes, scores);
            }
            catch (PythonServiceException exception) when (engine == AnalyticsEngine.Auto)
            {
                note = $"The Python service could not be used ({exception.Message}); the built-in method was used instead.";
            }
        }
        else if (engine == AnalyticsEngine.Python)
        {
            throw new ConflictException("The Python analytics service is not configured (Analytics:PythonService).");
        }

        var builtIn = TimeSeriesMath.DetectAnomalies(values, effectiveThreshold);
        return BuildAnomalyDto(info, "built-in", note, effectiveThreshold, history, builtIn.AnomalyIndexes, builtIn.Scores);
    }

    private static AnomalyDto BuildAnomalyDto(
        MetricInfo info,
        string engineUsed,
        string? note,
        double threshold,
        IReadOnlyList<SeriesPoint> history,
        IReadOnlyList<int> anomalyIndexes,
        IReadOnlyList<double> scores)
    {
        var anomalyIndexSet = anomalyIndexes.ToHashSet();
        var points = new List<AnomalyPoint>();
        for (var index = 0; index < history.Count; index++)
        {
            var score = index < scores.Count ? scores[index] : 0;
            points.Add(new AnomalyPoint(history[index].Day, history[index].Value, score, anomalyIndexSet.Contains(index)));
        }
        return new AnomalyDto(info.Key, info.Title, info.Unit, engineUsed, note, threshold, points);
    }

    private async Task<(ForecastResult Result, string EngineUsed, string? Note)> ForecastValuesAsync(
        List<double> values,
        int horizon,
        AnalyticsEngine engine,
        CancellationToken cancellationToken)
    {
        string? note = null;
        if (ShouldTryPython(engine))
        {
            try
            {
                var pythonResult = await pythonClient.ForecastAsync(values, horizon, 7, cancellationToken);
                var converted = new ForecastResult(pythonResult.Forecast, pythonResult.LowerBound, pythonResult.UpperBound, 0, 0, 0);
                return (converted, "python (" + pythonResult.Method + ")", null);
            }
            catch (PythonServiceException exception) when (engine == AnalyticsEngine.Auto)
            {
                note = $"The Python service could not be used ({exception.Message}); the built-in method was used instead.";
            }
        }
        else if (engine == AnalyticsEngine.Python)
        {
            throw new ConflictException("The Python analytics service is not configured (Analytics:PythonService).");
        }
        return (TimeSeriesMath.Forecast(values, horizon), "built-in (Holt linear trend)", note);
    }

    private bool ShouldTryPython(AnalyticsEngine engine)
    {
        return engine != AnalyticsEngine.BuiltIn && pythonClient.IsConfigured;
    }

    private static int ClampDays(int days) => Math.Clamp(days, MinimumHistoryDays, MaximumHistoryDays);

    private async Task<MetricInfo> FindMetricAsync(string metric, CancellationToken cancellationToken)
    {
        var info = AnalyticsMetrics.All.FirstOrDefault(candidate => string.Equals(candidate.Key, metric, StringComparison.OrdinalIgnoreCase))
            ?? throw new ValidationFailedException("metric", $"'{metric}' is not a known metric.");
        var permission = info.Key switch
        {
            AnalyticsMetrics.OrdersCompleted or AnalyticsMetrics.ScrapQuantity => Permissions.Production.Read,
            AnalyticsMetrics.Nonconformances => Permissions.Quality.Read,
            AnalyticsMetrics.DowntimeMinutes => Permissions.Machines.Read,
            AnalyticsMetrics.Breakdowns => Permissions.Maintenance.Read,
            _ => Permissions.Andon.Read,
        };
        await guard.DemandAsync(permission, cancellationToken);
        return info;
    }

    private async Task<IReadOnlyList<SeriesPoint>> LoadSeriesAsync(string metric, int days, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);
        var firstDay = today.AddDays(-(days - 1));
        var windowStart = new DateTimeOffset(firstDay.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var windowEnd = windowStart.AddDays(days);
        var valuesByDay = new Dictionary<DateOnly, double>();

        switch (metric)
        {
            case AnalyticsMetrics.OrdersCompleted:
            case AnalyticsMetrics.ScrapQuantity:
                var orders = await db.ProductionOrders.AsNoTracking()
                    .Where(order => order.ActualEnd != null && order.ActualEnd >= windowStart && order.ActualEnd < windowEnd
                        && (order.Status == OrderStatus.Completed || order.Status == OrderStatus.Closed))
                    .Select(order => new { order.ActualEnd, order.ScrapQuantity })
                    .ToListAsync(cancellationToken);
                foreach (var order in orders)
                {
                    var amount = metric == AnalyticsMetrics.OrdersCompleted ? 1.0 : (double)order.ScrapQuantity;
                    AddToDay(valuesByDay, order.ActualEnd!.Value, amount);
                }
                break;
            case AnalyticsMetrics.Nonconformances:
                var reportedTimes = await db.Nonconformances.AsNoTracking()
                    .Where(report => report.ReportedAtUtc >= windowStart && report.ReportedAtUtc < windowEnd)
                    .Select(report => report.ReportedAtUtc)
                    .ToListAsync(cancellationToken);
                foreach (var reportedAt in reportedTimes)
                {
                    AddToDay(valuesByDay, reportedAt, 1);
                }
                break;
            case AnalyticsMetrics.Breakdowns:
                var failureTimes = await db.MaintenanceWorkOrders.AsNoTracking()
                    .Where(workOrder => workOrder.Type == MaintenanceType.Breakdown
                        && workOrder.FailureStartedAtUtc != null
                        && workOrder.FailureStartedAtUtc >= windowStart && workOrder.FailureStartedAtUtc < windowEnd)
                    .Select(workOrder => workOrder.FailureStartedAtUtc!.Value)
                    .ToListAsync(cancellationToken);
                foreach (var failureStartedAt in failureTimes)
                {
                    AddToDay(valuesByDay, failureStartedAt, 1);
                }
                break;
            case AnalyticsMetrics.AndonCalls:
                var callTimes = await db.AndonCalls.AsNoTracking()
                    .Where(call => call.RaisedAtUtc >= windowStart && call.RaisedAtUtc < windowEnd)
                    .Select(call => call.RaisedAtUtc)
                    .ToListAsync(cancellationToken);
                foreach (var raisedAt in callTimes)
                {
                    AddToDay(valuesByDay, raisedAt, 1);
                }
                break;
            case AnalyticsMetrics.DowntimeMinutes:
                var now = clock.UtcNow;
                var downRecords = await db.MachineStateRecords.AsNoTracking()
                    .Where(record => record.State == MachineState.Down
                        && record.StartUtc < windowEnd && (record.EndUtc == null || record.EndUtc >= windowStart))
                    .ToListAsync(cancellationToken);
                for (var dayIndex = 0; dayIndex < days; dayIndex++)
                {
                    var dayStart = windowStart.AddDays(dayIndex);
                    var dayEnd = dayStart.AddDays(1);
                    var periodEnd = dayEnd < now ? dayEnd : now;
                    var minutes = downRecords.Sum(record => record.MinutesWithin(dayStart, periodEnd));
                    valuesByDay[DateOnly.FromDateTime(dayStart.UtcDateTime)] = Math.Round(minutes, 1);
                }
                break;
        }

        var points = new List<SeriesPoint>();
        for (var dayIndex = 0; dayIndex < days; dayIndex++)
        {
            var day = firstDay.AddDays(dayIndex);
            points.Add(new SeriesPoint(day, valuesByDay.GetValueOrDefault(day)));
        }
        return points;
    }

    private static void AddToDay(Dictionary<DateOnly, double> valuesByDay, DateTimeOffset moment, double amount)
    {
        var day = DateOnly.FromDateTime(moment.UtcDateTime);
        valuesByDay[day] = valuesByDay.GetValueOrDefault(day) + amount;
    }
}
