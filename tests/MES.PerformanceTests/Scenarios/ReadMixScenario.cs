namespace MES.PerformanceTests.Scenarios;

/// <summary>What portal users do most: open screens that list data. Each iteration reads several resources.</summary>
public sealed class ReadMixScenario : LoadScenario
{
    private static readonly string[] ReadUrls =
    [
        "/api/v1/auth/me",
        "/api/v1/organization/tree",
        "/api/v1/reporting/datasets",
        "/api/v1/analytics/metrics",
        "/api/v1/reporting/saved"
    ];

    public override string Name => "read-mix";

    public override string Description => "Authenticated reads: profile, organization, datasets, metrics, saved reports";

    public override async Task<string?> PrepareAsync(LoadTestContext context, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(context.Options.Password))
        {
            return "no password given (--password or MES_PERF_PASSWORD)";
        }

        await context.SignInAsync(cancellationToken);
        return null;
    }

    public override async Task ExecuteAsync(LoadTestContext context, CancellationToken cancellationToken)
    {
        foreach (var url in ReadUrls)
        {
            using var response = await context.GetTimedAsync(url, cancellationToken);
        }
    }
}
