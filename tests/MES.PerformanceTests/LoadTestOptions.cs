namespace MES.PerformanceTests;

/// <summary>Settings of one load test run, read from the command line.</summary>
public sealed class LoadTestOptions
{
    public string BaseUrl { get; init; } = "http://localhost:8081";

    public string UserName { get; init; } = "admin";

    /// <summary>Password of the load test user. Prefer the MES_PERF_PASSWORD environment variable.</summary>
    public string Password { get; init; } = "";

    /// <summary>Names of the scenarios to run, one after the other. Empty means every scenario that can run.</summary>
    public IReadOnlyList<string> ScenarioNames { get; init; } = Array.Empty<string>();

    /// <summary>Number of virtual users that send requests at the same time.</summary>
    public int Concurrency { get; init; } = 10;

    public int DurationSeconds { get; init; } = 30;

    public int WarmUpSeconds { get; init; } = 3;

    /// <summary>The run fails when the 95th percentile of a scenario is slower than this. Zero switches the check off.</summary>
    public double MaximumP95Milliseconds { get; init; } = 500;

    /// <summary>The run fails when more than this percentage of requests fail. Zero means no failure is tolerated.</summary>
    public double MaximumErrorPercent { get; init; } = 1;

    public string? GatewayKey { get; init; }

    public string? OutputFilePath { get; init; }

    public bool ShowHelp { get; init; }

    public static LoadTestOptions Parse(IReadOnlyList<string> arguments)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var showHelp = false;

        for (var index = 0; index < arguments.Count; index++)
        {
            var argument = arguments[index];
            if (argument is "--help" or "-h" or "/?")
            {
                showHelp = true;
                continue;
            }

            if (!argument.StartsWith("--", StringComparison.Ordinal))
            {
                throw new ArgumentException($"Unexpected argument '{argument}'. Use --help to list the options.");
            }

            var hasValue = index + 1 < arguments.Count;
            if (!hasValue)
            {
                throw new ArgumentException($"Option '{argument}' needs a value.");
            }

            values[argument[2..]] = arguments[index + 1];
            index++;
        }

        var scenarioText = values.GetValueOrDefault("scenarios", "");
        var scenarioNames = scenarioText
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();

        return new LoadTestOptions
        {
            BaseUrl = values.GetValueOrDefault("base-url", Environment.GetEnvironmentVariable("MES_PERF_BASE_URL") ?? "http://localhost:8081"),
            UserName = values.GetValueOrDefault("user", Environment.GetEnvironmentVariable("MES_PERF_USER") ?? "admin"),
            Password = values.GetValueOrDefault("password", Environment.GetEnvironmentVariable("MES_PERF_PASSWORD") ?? ""),
            ScenarioNames = scenarioNames,
            Concurrency = ParsePositiveInteger(values, "concurrency", 10),
            DurationSeconds = ParsePositiveInteger(values, "duration", 30),
            WarmUpSeconds = ParseNonNegativeInteger(values, "warm-up", 3),
            MaximumP95Milliseconds = ParseNumber(values, "max-p95-ms", 500),
            MaximumErrorPercent = ParseNumber(values, "max-error-percent", 1),
            GatewayKey = values.TryGetValue("gateway-key", out var gatewayKey)
                ? gatewayKey
                : Environment.GetEnvironmentVariable("MES_PERF_GATEWAY_KEY"),
            OutputFilePath = values.TryGetValue("output", out var outputFilePath) ? outputFilePath : null,
            ShowHelp = showHelp
        };
    }

    private static int ParsePositiveInteger(Dictionary<string, string> values, string name, int defaultValue)
    {
        var parsed = ParseNonNegativeInteger(values, name, defaultValue);
        if (parsed < 1)
        {
            throw new ArgumentException($"Option '--{name}' must be 1 or more.");
        }

        return parsed;
    }

    private static int ParseNonNegativeInteger(Dictionary<string, string> values, string name, int defaultValue)
    {
        if (!values.TryGetValue(name, out var text))
        {
            return defaultValue;
        }

        if (!int.TryParse(text, out var parsed) || parsed < 0)
        {
            throw new ArgumentException($"Option '--{name}' must be a whole number of 0 or more, not '{text}'.");
        }

        return parsed;
    }

    private static double ParseNumber(Dictionary<string, string> values, string name, double defaultValue)
    {
        if (!values.TryGetValue(name, out var text))
        {
            return defaultValue;
        }

        var parsedOk = double.TryParse(
            text,
            System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture,
            out var parsed);
        if (!parsedOk || parsed < 0)
        {
            throw new ArgumentException($"Option '--{name}' must be a number of 0 or more, not '{text}'.");
        }

        return parsed;
    }
}
