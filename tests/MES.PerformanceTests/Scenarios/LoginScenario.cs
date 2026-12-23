namespace MES.PerformanceTests.Scenarios;

/// <summary>
/// Sign-in throughput. Password hashing is deliberately slow, and the API limits sign-ins per minute
/// (Security:LoginRateLimitPerMinute), so raise that limit on the test system before running this scenario.
/// </summary>
public sealed class LoginScenario : LoadScenario
{
    public override string Name => "login";

    public override string Description => "POST /api/v1/auth/login";

    public override Task<string?> PrepareAsync(LoadTestContext context, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(context.Options.Password))
        {
            return Task.FromResult<string?>("no password given (--password or MES_PERF_PASSWORD)");
        }

        return Task.FromResult<string?>(null);
    }

    public override async Task ExecuteAsync(LoadTestContext context, CancellationToken cancellationToken)
    {
        var body = new { userName = context.Options.UserName, password = context.Options.Password };
        using var response = await context.PostTimedAsync("/api/v1/auth/login", body, cancellationToken);
    }
}
