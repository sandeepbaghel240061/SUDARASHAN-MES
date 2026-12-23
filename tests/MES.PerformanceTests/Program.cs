using System.Text.Json;
using MES.PerformanceTests;
using MES.PerformanceTests.Scenarios;

const int ExitCodeLimitsBroken = 1;
const int ExitCodeBadUsage = 2;

var availableScenarios = new LoadScenario[]
{
    new HealthScenario(),
    new LoginScenario(),
    new ReadMixScenario(),
    new ReportScenario(),
    new EdgeUploadScenario()
};

LoadTestOptions options;
try
{
    options = LoadTestOptions.Parse(args);
}
catch (ArgumentException exception)
{
    Console.Error.WriteLine(exception.Message);
    return ExitCodeBadUsage;
}

if (options.ShowHelp)
{
    PrintHelp(availableScenarios);
    return 0;
}

var unknownNames = options.ScenarioNames
    .Where(name => availableScenarios.All(scenario => !scenario.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
    .ToList();
if (unknownNames.Count > 0)
{
    Console.Error.WriteLine($"Unknown scenario(s): {string.Join(", ", unknownNames)}. Use --help to list them.");
    return ExitCodeBadUsage;
}

// "login" is left out of the default selection because it is limited by the API's sign-in rate limit.
var selectedScenarios = options.ScenarioNames.Count == 0
    ? availableScenarios.Where(scenario => scenario.Name != "login").ToList()
    : availableScenarios
        .Where(scenario => options.ScenarioNames.Contains(scenario.Name, StringComparer.OrdinalIgnoreCase))
        .ToList();

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArguments) =>
{
    eventArguments.Cancel = true;
    cancellation.Cancel();
};

using var httpClient = new HttpClient(new SocketsHttpHandler
{
    MaxConnectionsPerServer = Math.Max(options.Concurrency, 10),
    PooledConnectionLifetime = TimeSpan.FromMinutes(5)
})
{
    BaseAddress = new Uri(options.BaseUrl),
    Timeout = TimeSpan.FromSeconds(60)
};

Console.WriteLine($"Load test against {options.BaseUrl}: {options.Concurrency} virtual users, {options.DurationSeconds} s per scenario.");

var results = new List<ScenarioResult>();
var skippedScenarios = new List<string>();
var allProblems = new List<string>();

foreach (var scenario in selectedScenarios)
{
    var context = new LoadTestContext(options, httpClient);
    string? reasonToSkip;
    try
    {
        reasonToSkip = await scenario.PrepareAsync(context, cancellation.Token);
    }
    catch (Exception exception) when (exception is HttpRequestException or InvalidOperationException)
    {
        reasonToSkip = $"preparation failed: {exception.Message}";
    }

    if (reasonToSkip is not null)
    {
        Console.WriteLine($"- {scenario.Name}: skipped, {reasonToSkip}");
        skippedScenarios.Add($"{scenario.Name}: {reasonToSkip}");
        continue;
    }

    Console.WriteLine($"- {scenario.Name}: {scenario.Description}");
    var result = await new LoadRunner().RunAsync(scenario, context, cancellation.Token);
    results.Add(result);

    foreach (var problem in result.CheckLimits(options))
    {
        allProblems.Add($"{scenario.Name}: {problem}");
    }

    // The sign-in of one scenario must not leak into the next one.
    httpClient.DefaultRequestHeaders.Authorization = null;
}

PrintTable(results);
foreach (var skipped in skippedScenarios)
{
    Console.WriteLine($"Skipped {skipped}");
}

if (!string.IsNullOrWhiteSpace(options.OutputFilePath))
{
    var outputDocument = new
    {
        runAtUtc = DateTimeOffset.UtcNow,
        baseUrl = options.BaseUrl,
        concurrency = options.Concurrency,
        durationSeconds = options.DurationSeconds,
        maximumP95Milliseconds = options.MaximumP95Milliseconds,
        maximumErrorPercent = options.MaximumErrorPercent,
        results,
        skipped = skippedScenarios,
        problems = allProblems
    };
    var outputJson = JsonSerializer.Serialize(outputDocument, new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true });
    await File.WriteAllTextAsync(options.OutputFilePath, outputJson);
    Console.WriteLine($"Results written to {options.OutputFilePath}");
}

if (results.Count == 0)
{
    Console.Error.WriteLine("No scenario ran.");
    return ExitCodeLimitsBroken;
}

if (allProblems.Count > 0)
{
    Console.Error.WriteLine("LIMITS BROKEN:");
    foreach (var problem in allProblems)
    {
        Console.Error.WriteLine($"  {problem}");
    }

    return ExitCodeLimitsBroken;
}

Console.WriteLine("All limits held.");
return 0;

static void PrintTable(IReadOnlyList<ScenarioResult> results)
{
    Console.WriteLine();
    Console.WriteLine($"{"scenario",-14}{"requests",10}{"fail %",9}{"req/s",9}{"avg ms",9}{"p50",8}{"p95",8}{"p99",8}{"max",9}");
    foreach (var result in results)
    {
        Console.WriteLine(
            $"{result.Name,-14}{result.Requests,10}{result.ErrorPercent,9:F2}{result.RequestsPerSecond,9:F1}" +
            $"{result.AverageMilliseconds,9:F1}{result.P50Milliseconds,8:F0}{result.P95Milliseconds,8:F0}" +
            $"{result.P99Milliseconds,8:F0}{result.MaximumMilliseconds,9:F0}");
    }

    Console.WriteLine();
}

static void PrintHelp(IEnumerable<LoadScenario> scenarios)
{
    Console.WriteLine("MES.PerformanceTests: load test runner for a running SUDARASHAN-MES API");
    Console.WriteLine();
    Console.WriteLine("  dotnet run --project tests/MES.PerformanceTests -c Release -- [options]");
    Console.WriteLine();
    Console.WriteLine("Options:");
    Console.WriteLine("  --base-url <url>            API address (default http://localhost:8081, MES_PERF_BASE_URL)");
    Console.WriteLine("  --user <name>               user to sign in as (default admin, MES_PERF_USER)");
    Console.WriteLine("  --password <text>           password (MES_PERF_PASSWORD; prefer the variable)");
    Console.WriteLine("  --gateway-key <key>         edge gateway key for edge-upload (MES_PERF_GATEWAY_KEY)");
    Console.WriteLine("  --scenarios <a,b>           scenarios to run (default: all except login)");
    Console.WriteLine("  --concurrency <n>           virtual users (default 10)");
    Console.WriteLine("  --duration <seconds>        time per scenario (default 30)");
    Console.WriteLine("  --warm-up <seconds>         unrecorded warm-up per scenario (default 3)");
    Console.WriteLine("  --max-p95-ms <ms>           fail when p95 is slower (default 500, 0 = off)");
    Console.WriteLine("  --max-error-percent <n>     fail when more requests fail (default 1)");
    Console.WriteLine("  --output <file.json>        write the results as JSON");
    Console.WriteLine();
    Console.WriteLine("Scenarios:");
    foreach (var scenario in scenarios)
    {
        Console.WriteLine($"  {scenario.Name,-12}{scenario.Description}");
    }

    Console.WriteLine();
    Console.WriteLine("Exit code 0 = limits held, 1 = limits broken or nothing ran, 2 = wrong usage.");
}
