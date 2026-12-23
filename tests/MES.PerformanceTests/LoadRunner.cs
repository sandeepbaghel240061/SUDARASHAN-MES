using System.Diagnostics;

namespace MES.PerformanceTests;

/// <summary>Runs one scenario with a number of virtual users for a fixed time.</summary>
public sealed class LoadRunner
{
    public async Task<ScenarioResult> RunAsync(
        LoadScenario scenario,
        LoadTestContext context,
        CancellationToken cancellationToken)
    {
        var options = context.Options;

        if (options.WarmUpSeconds > 0)
        {
            // Warm-up requests are sent but not recorded (JIT compilation, connection pools, caches).
            context.StartRecordingInto(null);
            await RunVirtualUsersAsync(scenario, context, TimeSpan.FromSeconds(options.WarmUpSeconds), cancellationToken);
        }

        var statistics = new LatencyStatistics();
        context.StartRecordingInto(statistics);
        var stopwatch = Stopwatch.StartNew();
        await RunVirtualUsersAsync(scenario, context, TimeSpan.FromSeconds(options.DurationSeconds), cancellationToken);
        stopwatch.Stop();
        context.StartRecordingInto(null);

        return new ScenarioResult(
            scenario.Name,
            scenario.Description,
            options.Concurrency,
            stopwatch.Elapsed.TotalSeconds,
            statistics.RequestCount,
            statistics.FailureCount,
            statistics.RequestCount / Math.Max(stopwatch.Elapsed.TotalSeconds, 0.001),
            statistics.Average,
            statistics.Percentile(50),
            statistics.Percentile(95),
            statistics.Percentile(99),
            statistics.Maximum);
    }

    private static async Task RunVirtualUsersAsync(
        LoadScenario scenario,
        LoadTestContext context,
        TimeSpan duration,
        CancellationToken cancellationToken)
    {
        using var stopSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        stopSource.CancelAfter(duration);

        var virtualUsers = new List<Task>();
        for (var userNumber = 0; userNumber < context.Options.Concurrency; userNumber++)
        {
            virtualUsers.Add(RunOneVirtualUserAsync(scenario, context, stopSource.Token));
        }

        await Task.WhenAll(virtualUsers);
    }

    private static async Task RunOneVirtualUserAsync(
        LoadScenario scenario,
        LoadTestContext context,
        CancellationToken stopToken)
    {
        while (!stopToken.IsCancellationRequested)
        {
            try
            {
                await scenario.ExecuteAsync(context, stopToken);
            }
            catch (OperationCanceledException)
            {
                // The time is up. A request that was cut off is not counted.
                return;
            }
            catch (HttpRequestException)
            {
                // A refused connection is already recorded as a failed request by the timing wrapper.
                await Task.Delay(TimeSpan.FromMilliseconds(50), CancellationToken.None);
            }
        }
    }
}

public sealed record ScenarioResult(
    string Name,
    string Description,
    int Concurrency,
    double DurationSeconds,
    long Requests,
    long Failures,
    double RequestsPerSecond,
    double AverageMilliseconds,
    double P50Milliseconds,
    double P95Milliseconds,
    double P99Milliseconds,
    double MaximumMilliseconds)
{
    public double ErrorPercent => Requests == 0 ? 0 : 100.0 * Failures / Requests;

    /// <summary>Returns the reasons this result breaks the limits, or an empty list when it passes.</summary>
    public IReadOnlyList<string> CheckLimits(LoadTestOptions options)
    {
        var problems = new List<string>();

        if (Requests == 0)
        {
            problems.Add("no request completed");
        }

        if (options.MaximumP95Milliseconds > 0 && P95Milliseconds > options.MaximumP95Milliseconds)
        {
            problems.Add($"p95 {P95Milliseconds:F0} ms is slower than the limit of {options.MaximumP95Milliseconds:F0} ms");
        }

        if (ErrorPercent > options.MaximumErrorPercent)
        {
            problems.Add($"{ErrorPercent:F2} % of requests failed, the limit is {options.MaximumErrorPercent:F2} %");
        }

        return problems;
    }
}
