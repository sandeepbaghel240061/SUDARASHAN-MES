namespace MES.PerformanceTests;

/// <summary>One kind of traffic. A scenario is prepared once and then executed again and again by virtual users.</summary>
public abstract class LoadScenario
{
    public abstract string Name { get; }

    public abstract string Description { get; }

    /// <summary>Signs in, looks up ids and so on. Returns a reason when the scenario cannot run, otherwise null.</summary>
    public abstract Task<string?> PrepareAsync(LoadTestContext context, CancellationToken cancellationToken);

    /// <summary>Sends the requests of one iteration. Each request is timed through the context.</summary>
    public abstract Task ExecuteAsync(LoadTestContext context, CancellationToken cancellationToken);
}
