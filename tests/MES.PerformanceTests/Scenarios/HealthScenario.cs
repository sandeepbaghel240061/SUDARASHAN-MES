namespace MES.PerformanceTests.Scenarios;

/// <summary>Anonymous health check: measures the raw cost of the host, without any database work for the user.</summary>
public sealed class HealthScenario : LoadScenario
{
    public override string Name => "health";

    public override string Description => "GET /health (anonymous)";

    public override Task<string?> PrepareAsync(LoadTestContext context, CancellationToken cancellationToken)
    {
        return Task.FromResult<string?>(null);
    }

    public override async Task ExecuteAsync(LoadTestContext context, CancellationToken cancellationToken)
    {
        using var response = await context.GetTimedAsync("/health", cancellationToken);
    }
}
