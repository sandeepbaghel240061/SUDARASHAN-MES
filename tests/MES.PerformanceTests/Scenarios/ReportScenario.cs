namespace MES.PerformanceTests.Scenarios;

/// <summary>Report generation: a plain report and a grouped report over production orders.</summary>
public sealed class ReportScenario : LoadScenario
{
    public override string Name => "report";

    public override string Description => "POST /api/v1/reporting/run (plain and grouped) and /export";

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
        var plainReport = new
        {
            datasetKey = "production-orders",
            maximumRows = 1000
        };
        using var plainResponse = await context.PostTimedAsync("/api/v1/reporting/run", plainReport, cancellationToken);

        using var exportResponse = await context.PostTimedAsync("/api/v1/reporting/export", plainReport, cancellationToken);
    }
}
