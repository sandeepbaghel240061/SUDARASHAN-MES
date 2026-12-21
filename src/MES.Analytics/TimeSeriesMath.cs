namespace MES.Analytics;

/// <summary>Result of a forecast: the next values with a range that holds about 95 % of the cases.</summary>
public sealed record ForecastResult(
    IReadOnlyList<double> Forecast,
    IReadOnlyList<double> LowerBound,
    IReadOnlyList<double> UpperBound,
    double Alpha,
    double Beta,
    double ResidualStandardDeviation);

public sealed record AnomalyResult(
    IReadOnlyList<int> AnomalyIndexes,
    IReadOnlyList<double> Scores,
    double Threshold,
    double Median,
    double MedianAbsoluteDeviation);

/// <summary>
/// Small, dependable statistics for the shop floor: forecasting with Holt's linear trend method and anomaly detection
/// with the modified z-score (median and median absolute deviation, so a single big outlier cannot hide itself).
/// The Python service uses the same methods, so both engines give the same answer for the same data.
/// </summary>
public static class TimeSeriesMath
{
    public const double DefaultAnomalyThreshold = 3.5;
    private const double NormalConsistencyFactor = 0.6745;
    private const double IntervalFactor = 1.96;

    /// <summary>
    /// Holt's linear method. The smoothing factors alpha (level) and beta (trend) are chosen from a grid so that the
    /// squared one-step error is smallest.
    /// </summary>
    public static ForecastResult Forecast(IReadOnlyList<double> values, int horizon)
    {
        if (values.Count < 3)
        {
            throw new ArgumentException("A forecast needs at least 3 values.", nameof(values));
        }
        if (horizon < 1)
        {
            throw new ArgumentException("The horizon must be at least 1.", nameof(horizon));
        }

        var bestAlpha = 0.5;
        var bestBeta = 0.1;
        var bestError = double.MaxValue;
        foreach (var alpha in SmoothingGrid)
        {
            foreach (var beta in SmoothingGrid)
            {
                var error = OneStepSquaredError(values, alpha, beta, out _, out _);
                if (error < bestError)
                {
                    bestError = error;
                    bestAlpha = alpha;
                    bestBeta = beta;
                }
            }
        }

        OneStepSquaredError(values, bestAlpha, bestBeta, out var level, out var trend);
        var residualCount = Math.Max(1, values.Count - 2);
        var residualStandardDeviation = Math.Sqrt(bestError / residualCount);

        var forecast = new List<double>();
        var lowerBound = new List<double>();
        var upperBound = new List<double>();
        for (var step = 1; step <= horizon; step++)
        {
            var predicted = level + step * trend;
            var spread = IntervalFactor * residualStandardDeviation * Math.Sqrt(step);
            forecast.Add(Math.Round(predicted, 4));
            lowerBound.Add(Math.Round(predicted - spread, 4));
            upperBound.Add(Math.Round(predicted + spread, 4));
        }
        return new ForecastResult(forecast, lowerBound, upperBound, bestAlpha, bestBeta, Math.Round(residualStandardDeviation, 4));
    }

    /// <summary>Marks values whose modified z-score is above the threshold (default 3.5).</summary>
    public static AnomalyResult DetectAnomalies(IReadOnlyList<double> values, double threshold = DefaultAnomalyThreshold)
    {
        if (values.Count < 3)
        {
            throw new ArgumentException("Anomaly detection needs at least 3 values.", nameof(values));
        }
        if (threshold <= 0)
        {
            throw new ArgumentException("The threshold must be above 0.", nameof(threshold));
        }
        var median = Median(values);
        var deviations = values.Select(value => Math.Abs(value - median)).ToList();
        var medianAbsoluteDeviation = Median(deviations);

        var scores = new List<double>();
        var anomalyIndexes = new List<int>();
        for (var index = 0; index < values.Count; index++)
        {
            double score;
            if (medianAbsoluteDeviation > 0)
            {
                score = NormalConsistencyFactor * (values[index] - median) / medianAbsoluteDeviation;
            }
            else
            {
                // More than half of the values are identical; anything that differs at all stands out.
                score = values[index] == median ? 0 : Math.Sign(values[index] - median) * double.PositiveInfinity;
            }
            var reportedScore = double.IsInfinity(score) ? Math.Sign(score) * 999.0 : Math.Round(score, 3);
            scores.Add(reportedScore);
            if (Math.Abs(reportedScore) > threshold)
            {
                anomalyIndexes.Add(index);
            }
        }
        return new AnomalyResult(anomalyIndexes, scores, threshold, median, medianAbsoluteDeviation);
    }

    public static double Median(IReadOnlyList<double> values)
    {
        var sorted = values.OrderBy(value => value).ToList();
        var middle = sorted.Count / 2;
        return sorted.Count % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2.0;
    }

    private static readonly double[] SmoothingGrid = [0.1, 0.2, 0.3, 0.4, 0.5, 0.6, 0.7, 0.8, 0.9];

    private static double OneStepSquaredError(
        IReadOnlyList<double> values,
        double alpha,
        double beta,
        out double finalLevel,
        out double finalTrend)
    {
        var level = values[0];
        var trend = values[1] - values[0];
        var squaredError = 0.0;
        for (var index = 1; index < values.Count; index++)
        {
            var predicted = level + trend;
            var error = values[index] - predicted;
            squaredError += error * error;
            var previousLevel = level;
            level = alpha * values[index] + (1 - alpha) * (level + trend);
            trend = beta * (level - previousLevel) + (1 - beta) * trend;
        }
        finalLevel = level;
        finalTrend = trend;
        return squaredError;
    }
}
